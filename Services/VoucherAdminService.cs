using Microsoft.EntityFrameworkCore;
using SaigonBite.Web.Data;
using SaigonBite.Web.Data.Entities;
using SaigonBite.Web.Models;

namespace SaigonBite.Web.Services;

/// <summary>Admin voucher CRUD for FR16. Pricing calculations remain in PricingService (BR9/BR10).</summary>
public sealed class VoucherAdminService
{
    private readonly SaigonBiteContext _db;
    public VoucherAdminService(SaigonBiteContext db) => _db = db;

    public async Task<IReadOnlyList<VoucherAdminRow>> GetAllAsync(CancellationToken ct = default)
    {
        var vouchers = await _db.Vouchers.AsNoTracking().OrderBy(x => x.Code).ToListAsync(ct);
        var usage = await _db.Orders.AsNoTracking().Where(x => x.VoucherId != null)
            .GroupBy(x => x.VoucherId!.Value).Select(g => new { Id = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Id, x => x.Count, ct);
        return vouchers.Select(x => new VoucherAdminRow(x.VoucherId, x.Code, x.Type, x.Value,
            x.MaxDiscount, x.MinSubtotal, x.ValidFrom, x.ValidTo, x.IsActive,
            usage.GetValueOrDefault(x.VoucherId))).ToList();
    }

    public async Task<int> CreateAsync(VoucherCommand command, CancellationToken ct = default)
    {
        Validate(command);
        var code = NormalizeCode(command.Code);
        if (await _db.Vouchers.AnyAsync(x => x.Code == code, ct))
            throw new DomainException("A voucher with this code already exists.");
        var voucher = new Voucher
        {
            Code = code, Type = command.Type.ToUpperInvariant(), Value = command.Value,
            MaxDiscount = command.MaxDiscount, MinSubtotal = command.MinSubtotal,
            ValidFrom = command.ValidFrom, ValidTo = command.ValidTo, IsActive = true
        };
        _db.Vouchers.Add(voucher);
        await _db.SaveChangesAsync(ct);
        return voucher.VoucherId;
    }

    public async Task UpdateAsync(int voucherId, VoucherCommand command, CancellationToken ct = default)
    {
        Validate(command);
        var voucher = await _db.Vouchers.SingleOrDefaultAsync(x => x.VoucherId == voucherId, ct)
            ?? throw new DomainException("Voucher not found.");
        var code = NormalizeCode(command.Code);
        if (await _db.Vouchers.AnyAsync(x => x.VoucherId != voucherId && x.Code == code, ct))
            throw new DomainException("A voucher with this code already exists.");
        voucher.Code = code;
        voucher.Type = command.Type.ToUpperInvariant();
        voucher.Value = command.Value;
        voucher.MaxDiscount = command.MaxDiscount;
        voucher.MinSubtotal = command.MinSubtotal;
        voucher.ValidFrom = command.ValidFrom;
        voucher.ValidTo = command.ValidTo;
        await _db.SaveChangesAsync(ct);
    }

    public async Task SetActiveAsync(int voucherId, bool active, CancellationToken ct = default)
    {
        var voucher = await _db.Vouchers.SingleOrDefaultAsync(x => x.VoucherId == voucherId, ct)
            ?? throw new DomainException("Voucher not found.");
        voucher.IsActive = active;
        await _db.SaveChangesAsync(ct);
    }

    private static void Validate(VoucherCommand command)
    {
        if (command is null || string.IsNullOrWhiteSpace(command.Code) || command.Code.Trim().Length > 40)
            throw new DomainException("Voucher code is required and must be 40 characters or fewer.");
        if (command.Type is null || !(command.Type.Equals("PERCENT", StringComparison.OrdinalIgnoreCase)
            || command.Type.Equals("FIXED", StringComparison.OrdinalIgnoreCase)))
            throw new DomainException("Voucher type must be PERCENT or FIXED.");
        if (command.Value < 0m || command.MaxDiscount < 0m || command.MinSubtotal < 0m)
            throw new DomainException("Voucher value, maximum discount and minimum subtotal cannot be negative.");
        if (command.Type.Equals("PERCENT", StringComparison.OrdinalIgnoreCase) && command.Value > 100m)
            throw new DomainException("Percentage voucher value must be between 0 and 100.");
        if (command.ValidTo < command.ValidFrom)
            throw new DomainException("Voucher end date must be on or after its start date.");
    }

    private static string NormalizeCode(string code) => code.Trim().ToUpperInvariant();
}
