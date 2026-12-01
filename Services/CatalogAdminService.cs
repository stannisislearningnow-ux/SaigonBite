using Microsoft.EntityFrameworkCore;
using SaigonBite.Web.Data;
using SaigonBite.Web.Data.Entities;
using SaigonBite.Web.Models;

namespace SaigonBite.Web.Services;

/// <summary>Admin catalog CRUD for FR15. Referenced brands and menu items are soft-deactivated.</summary>
public sealed class CatalogAdminService
{
    private readonly SaigonBiteContext _db;
    public CatalogAdminService(SaigonBiteContext db) => _db = db;

    public async Task<IReadOnlyList<BrandAdminRow>> GetBrandsAsync(CancellationToken ct = default)
    {
        var brands = await _db.Brands.AsNoTracking().OrderBy(x => x.Name).ToListAsync(ct);
        var itemCounts = await _db.MenuItems.AsNoTracking().GroupBy(x => x.BrandId)
            .Select(g => new { Id = g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Id, x => x.Count, ct);
        var hubCounts = await _db.HubBrands.AsNoTracking().GroupBy(x => x.BrandId)
            .Select(g => new { Id = g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Id, x => x.Count, ct);
        return brands.Select(x => new BrandAdminRow(x.BrandId, x.Name, x.Description, x.IsActive,
            itemCounts.GetValueOrDefault(x.BrandId), hubCounts.GetValueOrDefault(x.BrandId))).ToList();
    }

    public async Task<int> CreateBrandAsync(BrandCommand command, CancellationToken ct = default)
    {
        ValidateBrand(command);
        var name = command.Name.Trim();
        if (await _db.Brands.AnyAsync(x => x.Name == name, ct))
            throw new DomainException("A brand with this name already exists.");
        var brand = new Brand { Name = name, Description = Clean(command.Description), IsActive = true };
        _db.Brands.Add(brand);
        await _db.SaveChangesAsync(ct);
        return brand.BrandId;
    }

    public async Task UpdateBrandAsync(int brandId, BrandCommand command, CancellationToken ct = default)
    {
        ValidateBrand(command);
        var brand = await _db.Brands.SingleOrDefaultAsync(x => x.BrandId == brandId, ct)
            ?? throw new DomainException("Brand not found.");
        var name = command.Name.Trim();
        if (await _db.Brands.AnyAsync(x => x.BrandId != brandId && x.Name == name, ct))
            throw new DomainException("A brand with this name already exists.");
        brand.Name = name;
        brand.Description = Clean(command.Description);
        await _db.SaveChangesAsync(ct);
    }

    public async Task SetBrandActiveAsync(int brandId, bool active, CancellationToken ct = default)
    {
        var brand = await _db.Brands.SingleOrDefaultAsync(x => x.BrandId == brandId, ct)
            ?? throw new DomainException("Brand not found.");
        brand.IsActive = active;
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<MenuItemAdminRow>> GetMenuItemsAsync(CancellationToken ct = default)
        => await (from item in _db.MenuItems.AsNoTracking()
                  join brand in _db.Brands.AsNoTracking() on item.BrandId equals brand.BrandId
                  orderby brand.Name, item.Name
                  select new MenuItemAdminRow(item.MenuItemId, item.BrandId, brand.Name, item.Name,
                      item.Category, item.Description, item.Price, item.IsAvailable, item.IsActive,
                      _db.OrderLines.Count(line => line.MenuItemId == item.MenuItemId)))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<IdNameOption>> GetActiveBrandOptionsAsync(CancellationToken ct = default)
        => await _db.Brands.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Name)
            .Select(x => new IdNameOption(x.BrandId, x.Name)).ToListAsync(ct);

    public async Task<int> CreateMenuItemAsync(MenuItemCommand command, CancellationToken ct = default)
    {
        ValidateMenuItem(command);
        if (!await _db.Brands.AnyAsync(x => x.BrandId == command.BrandId && x.IsActive, ct))
            throw new DomainException("Select an existing active brand.");
        var item = new MenuItem
        {
            BrandId = command.BrandId, Name = command.Name.Trim(), Category = command.Category.Trim(),
            Description = Clean(command.Description), Price = command.Price,
            IsAvailable = command.IsAvailable, IsActive = true
        };
        _db.MenuItems.Add(item);
        await _db.SaveChangesAsync(ct);
        return item.MenuItemId;
    }

    public async Task UpdateMenuItemAsync(int menuItemId, MenuItemCommand command, CancellationToken ct = default)
    {
        ValidateMenuItem(command);
        var item = await _db.MenuItems.SingleOrDefaultAsync(x => x.MenuItemId == menuItemId, ct)
            ?? throw new DomainException("Menu item not found.");
        if (!await _db.Brands.AnyAsync(x => x.BrandId == command.BrandId && x.IsActive, ct))
            throw new DomainException("Select an existing active brand.");
        item.BrandId = command.BrandId;
        item.Name = command.Name.Trim();
        item.Category = command.Category.Trim();
        item.Description = Clean(command.Description);
        item.Price = command.Price;
        item.IsAvailable = command.IsAvailable;
        await _db.SaveChangesAsync(ct);
    }

    public async Task SetMenuItemActiveAsync(int menuItemId, bool active, CancellationToken ct = default)
    {
        var item = await _db.MenuItems.SingleOrDefaultAsync(x => x.MenuItemId == menuItemId, ct)
            ?? throw new DomainException("Menu item not found.");
        item.IsActive = active;
        if (!active) item.IsAvailable = false;
        await _db.SaveChangesAsync(ct);
    }

    public async Task SetMenuItemAvailabilityAsync(int menuItemId, bool available, CancellationToken ct = default)
    {
        var item = await _db.MenuItems.SingleOrDefaultAsync(x => x.MenuItemId == menuItemId, ct)
            ?? throw new DomainException("Menu item not found.");
        if (available && !item.IsActive)
            throw new DomainException("An inactive menu item cannot be made available. Reactivate it first.");
        item.IsAvailable = available;
        await _db.SaveChangesAsync(ct);
    }


    /// <summary>
    /// Permanently removes an inactive menu item only when no historical order line references it.
    /// The SQL foreign key is a final safeguard if a new reference appears concurrently.
    /// </summary>
    public async Task DeleteMenuItemPermanentlyAsync(int menuItemId, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var item = await _db.MenuItems.SingleOrDefaultAsync(x => x.MenuItemId == menuItemId, ct)
            ?? throw new DomainException("Menu item not found.");

        if (item.IsActive)
            throw new DomainException("Deactivate this menu item before permanently deleting it.");

        var orderLineCount = await _db.OrderLines.CountAsync(x => x.MenuItemId == menuItemId, ct);
        if (orderLineCount > 0)
            throw new DomainException($"Cannot permanently delete this menu item because {orderLineCount} historical order line(s) reference it. Keep it deactivated so old orders and reports remain intact.");

        _db.MenuItems.Remove(item);
        try
        {
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            throw new DomainException("The menu item became referenced by another record and cannot be permanently deleted. It has been kept in the database.");
        }
    }

    /// <summary>
    /// Permanently removes an inactive brand only after all its menu items have been removed.
    /// HubBrands rows are current hub assignments, not order history, so those links are removed
    /// in the same transaction once the brand has no menu-item or order-line references.
    /// </summary>
    public async Task DeleteBrandPermanentlyAsync(int brandId, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var brand = await _db.Brands.SingleOrDefaultAsync(x => x.BrandId == brandId, ct)
            ?? throw new DomainException("Brand not found.");

        if (brand.IsActive)
            throw new DomainException("Deactivate this brand before permanently deleting it.");

        var menuItemCount = await _db.MenuItems.CountAsync(x => x.BrandId == brandId, ct);
        if (menuItemCount > 0)
            throw new DomainException($"Cannot permanently delete this brand because it still has {menuItemCount} menu item(s). Permanently delete only unreferenced menu items first; items used by orders must remain deactivated.");

        var hubLinks = await _db.HubBrands.Where(x => x.BrandId == brandId).ToListAsync(ct);
        _db.HubBrands.RemoveRange(hubLinks);
        _db.Brands.Remove(brand);
        try
        {
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            throw new DomainException("The brand is still referenced by another record and cannot be permanently deleted. It has been kept in the database.");
        }
    }
    private static void ValidateBrand(BrandCommand command)
    {
        if (command is null || string.IsNullOrWhiteSpace(command.Name) || command.Name.Trim().Length > 100)
            throw new DomainException("Brand name is required and must be 100 characters or fewer.");
        if (command.Description?.Length > 500)
            throw new DomainException("Brand description cannot exceed 500 characters.");
    }

    private static void ValidateMenuItem(MenuItemCommand command)
    {
        if (command is null || command.BrandId <= 0)
            throw new DomainException("Choose a brand for this menu item.");
        if (string.IsNullOrWhiteSpace(command.Name) || command.Name.Trim().Length > 120)
            throw new DomainException("Menu item name is required and must be 120 characters or fewer.");
        if (string.IsNullOrWhiteSpace(command.Category) || command.Category.Trim().Length > 80)
            throw new DomainException("Category is required and must be 80 characters or fewer.");
        if (command.Description?.Length > 500)
            throw new DomainException("Menu item description cannot exceed 500 characters.");
        if (command.Price < 0m)
            throw new DomainException("Menu item price cannot be negative.");
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
