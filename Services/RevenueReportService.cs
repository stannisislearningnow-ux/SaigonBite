using Microsoft.EntityFrameworkCore;
using SaigonBite.Web.Data;
using SaigonBite.Web.ViewModels;

namespace SaigonBite.Web.Services;

/// <summary>
/// R1 (FR18), owned by UC1 owner. Cancelled and Failed orders are excluded.
/// Category revenue uses each order line's category and price snapshots.
/// Payment-method revenue uses the order's final rounded total.
/// </summary>
public sealed class RevenueReportService
{
    private readonly SaigonBiteContext _db;
    public RevenueReportService(SaigonBiteContext db) => _db = db;

    public async Task<RevenueReportVm> BuildAsync(DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        if (to < from) throw new DomainException("The end date must not be earlier than the start date.");

        // Input dates are Vietnam-local dates. The end date is inclusive.
        var start = new DateTimeOffset(from.ToDateTime(TimeOnly.MinValue), TimeSpan.FromHours(7));
        var endExclusive = new DateTimeOffset(to.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.FromHours(7));

        var includedOrders = await _db.Set<SaigonBite.Web.Data.Entities.Order>()
            .Where(o => o.PlacedAt >= start && o.PlacedAt < endExclusive
                && o.Status != "Cancelled" && o.Status != "Failed")
            .ToListAsync(ct);

        var orderIds = includedOrders.Select(o => o.OrderId).ToList();
        var lines = await _db.Set<SaigonBite.Web.Data.Entities.OrderLine>()
            .Where(l => orderIds.Contains(l.OrderId)).ToListAsync(ct);

        var category = lines.GroupBy(l => l.CategorySnapshot)
            .Select(g => new RevenueCategoryVm
            {
                Category = g.Key,
                Revenue = g.Sum(x => x.LineTotal)
            })
            .OrderByDescending(x => x.Revenue).ToList();

        var payment = includedOrders.GroupBy(o => o.PaymentMethod)
            .Select(g => new RevenuePaymentVm
            {
                Method = g.Key,
                Revenue = g.Sum(x => x.RoundedTotal)
            })
            .OrderByDescending(x => x.Revenue).ToList();

        return new RevenueReportVm
        {
            From = from,
            To = to,
            TotalRevenue = includedOrders.Sum(x => x.RoundedTotal),
            ByCategory = category,
            ByPaymentMethod = payment
        };
    }
}
