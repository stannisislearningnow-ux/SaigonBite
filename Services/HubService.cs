using Microsoft.EntityFrameworkCore;
using SaigonBite.Web.Data;
using SaigonBite.Web.Data.Entities;
using SaigonBite.Web.Models;

namespace SaigonBite.Web.Services;

/// <summary>
/// UC2 application service. Owns hub CRUD, brand-to-hub assignment and the
/// live load calculation consumed by hub administration and UC1 (FR4/FR14).
/// Load is derived from Orders; it is never stored as an editable Hub field.
/// </summary>
public sealed class HubService
{
    private const decimal NewOrderBlockPercent = 90m;
    private readonly SaigonBiteContext _db;

    public HubService(SaigonBiteContext db) => _db = db;

    public async Task<IReadOnlyList<HubSummary>> GetAllAsync(CancellationToken ct = default)
    {
        var hubs = await _db.Hubs.AsNoTracking().OrderBy(h => h.Name).ToListAsync(ct);
        var activeCounts = await _db.Orders.AsNoTracking()
            .Where(o => o.Status == "Confirmed" || o.Status == "Preparing")
            .GroupBy(o => o.HubId)
            .Select(g => new { HubId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.HubId, x => x.Count, ct);

        return hubs.Select(h => ToSummary(h, activeCounts.GetValueOrDefault(h.HubId))).ToList();
    }

    public async Task<HubDetails?> GetDetailsAsync(int hubId, CancellationToken ct = default)
    {
        var hub = await _db.Hubs.AsNoTracking().SingleOrDefaultAsync(h => h.HubId == hubId, ct);
        if (hub is null) return null;

        var activeCount = await _db.Orders.AsNoTracking().CountAsync(o =>
            o.HubId == hubId && (o.Status == "Confirmed" || o.Status == "Preparing"), ct);

        var brands = await (from link in _db.HubBrands.AsNoTracking()
                            join brand in _db.Brands.AsNoTracking() on link.BrandId equals brand.BrandId
                            where link.HubId == hubId
                            orderby brand.Name
                            select new HubBrandInfo(brand.BrandId, brand.Name, brand.IsActive))
            .ToListAsync(ct);

        return new HubDetails(ToSummary(hub, activeCount), brands);
    }

    public async Task<IReadOnlyList<HubBrandOption>> GetActiveBrandsAsync(CancellationToken ct = default)
        => await _db.Brands.AsNoTracking().Where(b => b.IsActive).OrderBy(b => b.Name)
            .Select(b => new HubBrandOption(b.BrandId, b.Name)).ToListAsync(ct);

    public async Task<int> CreateAsync(HubUpsertCommand command, CancellationToken ct = default)
    {
        Validate(command);
        var brandIds = await ValidateActiveBrandsAsync(command.BrandIds, ct);

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var hub = new Hub
        {
            Name = command.Name.Trim(), District = command.District.Trim(),
            Address = command.Address.Trim(), Capacity = command.Capacity, IsActive = true
        };
        _db.Hubs.Add(hub);
        await _db.SaveChangesAsync(ct);

        foreach (var brandId in brandIds)
            _db.HubBrands.Add(new HubBrand { HubId = hub.HubId, BrandId = brandId });

        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return hub.HubId;
    }

    public async Task UpdateAsync(int hubId, HubUpsertCommand command, CancellationToken ct = default)
    {
        Validate(command);
        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        var hub = await _db.Hubs.SingleOrDefaultAsync(h => h.HubId == hubId, ct);
        if (hub is null || !hub.IsActive)
            throw new DomainException("This hub no longer exists or is inactive. No changes were saved (E3).");

        var desiredBrandIds = await ValidateActiveBrandsAsync(command.BrandIds, ct);
        hub.Name = command.Name.Trim();
        hub.District = command.District.Trim();
        hub.Address = command.Address.Trim();
        hub.Capacity = command.Capacity;

        var existingLinks = await _db.HubBrands.Where(x => x.HubId == hubId).ToListAsync(ct);
        var activeBrandIds = await _db.Brands.Where(b => b.IsActive).Select(b => b.BrandId).ToListAsync(ct);
        var removeLinks = existingLinks.Where(x =>
            activeBrandIds.Contains(x.BrandId) && !desiredBrandIds.Contains(x.BrandId)).ToList();
        _db.HubBrands.RemoveRange(removeLinks);

        var existingBrandIds = existingLinks.Select(x => x.BrandId).ToHashSet();
        foreach (var brandId in desiredBrandIds.Where(id => !existingBrandIds.Contains(id)))
            _db.HubBrands.Add(new HubBrand { HubId = hubId, BrandId = brandId });

        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task DeactivateAsync(int hubId, CancellationToken ct = default)
    {
        var hub = await _db.Hubs.SingleOrDefaultAsync(h => h.HubId == hubId, ct)
            ?? throw new DomainException("Hub not found.");
        if (!hub.IsActive) throw new DomainException("This hub is already inactive.");

        // Soft-deactivate, whether or not a hub is referenced. This retains
        // HubBrand and Orders references and keeps history/reporting readable.
        hub.IsActive = false;
        await _db.SaveChangesAsync(ct);
    }

    private async Task<List<int>> ValidateActiveBrandsAsync(
        IReadOnlyCollection<int>? requestedBrandIds, CancellationToken ct)
    {
        var ids = (requestedBrandIds ?? Array.Empty<int>()).Where(id => id > 0).Distinct().ToList();
        if (ids.Count == 0) return [];
        var valid = await _db.Brands.Where(b => ids.Contains(b.BrandId) && b.IsActive)
            .Select(b => b.BrandId).ToListAsync(ct);
        if (valid.Count != ids.Count)
            throw new DomainException("Select only existing, active brands (FR15).");
        return valid;
    }

    private static void Validate(HubUpsertCommand command)
    {
        if (command is null) throw new DomainException("Hub details are required.");
        if (string.IsNullOrWhiteSpace(command.Name) || command.Name.Trim().Length > 100)
            throw new DomainException("Hub name is required and must be 100 characters or fewer.");
        if (string.IsNullOrWhiteSpace(command.District) || command.District.Trim().Length > 80)
            throw new DomainException("District is required and must be 80 characters or fewer.");
        if (string.IsNullOrWhiteSpace(command.Address) || command.Address.Trim().Length > 255)
            throw new DomainException("Address is required and must be 255 characters or fewer.");
        if (command.Capacity <= 0)
            throw new DomainException("Kitchen capacity must be a positive whole number (FR14/BR8).");
    }

    private static HubSummary ToSummary(Hub hub, int activeOrderCount)
    {
        var load = hub.Capacity <= 0 ? 100m : activeOrderCount * 100m / hub.Capacity;
        var accepting = hub.IsActive && load < NewOrderBlockPercent;
        var label = !hub.IsActive ? "Inactive" : load >= NewOrderBlockPercent
            ? "Capacity blocked" : "Accepting orders";
        return new HubSummary(hub.HubId, hub.Name, hub.District, hub.Address, hub.Capacity,
            activeOrderCount, load, hub.IsActive, accepting, label);
    }
}
