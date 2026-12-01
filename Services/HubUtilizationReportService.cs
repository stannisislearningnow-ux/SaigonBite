using Microsoft.EntityFrameworkCore;
using SaigonBite.Web.Data;
using SaigonBite.Web.Models;

namespace SaigonBite.Web.Services;

/// <summary>
/// R2 Hub Utilization Report (FR19). Orders handled means orders that reached
/// Confirmed in the selected Vietnam-local date range. Preparation time is
/// Confirmed-to-Ready. Live load is current Confirmed/Preparing divided by capacity.
/// </summary>
public sealed class HubUtilizationReportService
{
    private readonly SaigonBiteContext _db;
    public HubUtilizationReportService(SaigonBiteContext db) => _db = db;

    public async Task<HubUtilizationReport> BuildAsync(
        DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        if (to < from) throw new DomainException("The end date must not be earlier than the start date.");

        var start = new DateTimeOffset(from.ToDateTime(TimeOnly.MinValue), TimeSpan.FromHours(7));
        var endExclusive = new DateTimeOffset(to.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.FromHours(7));
        bool InRange(DateTimeOffset value) => value >= start && value < endExclusive;

        // Materialize these compact domain sets before aggregation. This also
        // avoids provider-specific DateTimeOffset translation differences.
        var hubs = await _db.Hubs.AsNoTracking().OrderBy(h => h.Name).ToListAsync(ct);
        var orders = await _db.Orders.AsNoTracking().ToListAsync(ct);
        var histories = await _db.OrderStatusHistories.AsNoTracking()
            .Where(h => h.ToStatus == "Confirmed" || h.ToStatus == "Ready")
            .ToListAsync(ct);

        var orderById = orders.ToDictionary(o => o.OrderId);
        var confirmations = histories
            .Where(h => h.ToStatus == "Confirmed" && InRange(h.ChangedAt))
            .GroupBy(h => h.OrderId)
            .Select(g => g.OrderBy(x => x.ChangedAt).First())
            .Where(h => orderById.ContainsKey(h.OrderId)).ToList();

        var handledByHub = confirmations.GroupBy(h => orderById[h.OrderId].HubId)
            .ToDictionary(g => g.Key, g => g.Count());

        var durationsByHub = new Dictionary<int, List<double>>();
        foreach (var confirmation in confirmations)
        {
            var order = orderById[confirmation.OrderId];
            var ready = histories.Where(h => h.OrderId == confirmation.OrderId &&
                    h.ToStatus == "Ready" && h.ChangedAt >= confirmation.ChangedAt)
                .OrderBy(h => h.ChangedAt).FirstOrDefault();
            if (ready is null) continue;
            var minutes = (ready.ChangedAt - confirmation.ChangedAt).TotalMinutes;
            if (minutes < 0) continue;
            if (!durationsByHub.TryGetValue(order.HubId, out var values))
            {
                values = [];
                durationsByHub[order.HubId] = values;
            }
            values.Add(minutes);
        }

        var liveOrders = orders.Where(o => o.Status == "Confirmed" || o.Status == "Preparing")
            .GroupBy(o => o.HubId).ToDictionary(g => g.Key, g => g.Count());
        var quietDiscounts = orders.Where(o => InRange(o.PlacedAt) && o.QuietKitchenDiscount > 0m)
            .GroupBy(o => o.HubId).ToDictionary(g => g.Key, g => g.Count());

        var rows = hubs.Select(hub =>
        {
            var activeCount = liveOrders.GetValueOrDefault(hub.HubId);
            var load = hub.Capacity <= 0 ? 100m : activeCount * 100m / hub.Capacity;
            var durations = durationsByHub.GetValueOrDefault(hub.HubId) ?? [];
            return new HubUtilizationRow(hub.HubId, hub.Name, hub.District, hub.Capacity,
                handledByHub.GetValueOrDefault(hub.HubId),
                durations.Count == 0 ? null : (decimal)durations.Average(),
                activeCount, load, quietDiscounts.GetValueOrDefault(hub.HubId), hub.IsActive);
        }).ToList();

        var allDurations = durationsByHub.Values.SelectMany(x => x).ToList();
        return new HubUtilizationReport(from, to, rows.Sum(x => x.OrdersHandled),
            allDurations.Count == 0 ? null : (decimal)allDurations.Average(),
            rows.Sum(x => x.QuietKitchenDiscountCount), rows);
    }
}
