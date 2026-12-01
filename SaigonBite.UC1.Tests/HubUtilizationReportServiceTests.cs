using Microsoft.EntityFrameworkCore;
using SaigonBite.Web.Data.Entities;
using SaigonBite.Web.Services;
using Xunit;

namespace SaigonBite.UC1.Tests;

public sealed class HubUtilizationReportServiceTests
{
    [Fact]
    public async Task R2_reports_confirmed_orders_prep_time_current_load_and_quiet_discounts()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var placedAt = new DateTimeOffset(2026, 11, 15, 9, 0, 0, TimeSpan.FromHours(7));
        var confirmedAt = placedAt.AddMinutes(4);
        var readyAt = confirmedAt.AddMinutes(35);
        var order = await database.AddOrderAsync("Ready");
        await database.AddOrderAsync("Preparing");
        order.PlacedAt = placedAt;
        order.QuietKitchenDiscount = 8_000m;
        await database.Context.SaveChangesAsync();
        database.Context.OrderStatusHistories.AddRange(
            new OrderStatusHistory
            {
                OrderId = order.OrderId, FromStatus = "Placed", ToStatus = "Confirmed",
                ChangedByUserId = database.KitchenStaff.UserId, ChangedAt = confirmedAt,
                Reason = null, CashConfirmed = false
            },
            new OrderStatusHistory
            {
                OrderId = order.OrderId, FromStatus = "Preparing", ToStatus = "Ready",
                ChangedByUserId = database.KitchenStaff.UserId, ChangedAt = readyAt,
                Reason = null, CashConfirmed = false
            });
        await database.Context.SaveChangesAsync();

        var service = new HubUtilizationReportService(database.Context);
        var report = await service.BuildAsync(new DateOnly(2026, 11, 15), new DateOnly(2026, 11, 15));
        var row = Assert.Single(report.Hubs);

        Assert.Equal(1, report.TotalOrdersHandled);
        Assert.Equal(35m, report.AveragePreparationMinutes!.Value);
        Assert.Equal(1, row.OrdersHandled);
        Assert.Equal(35m, row.AveragePreparationMinutes!.Value);
        Assert.Equal(10m, row.CurrentLoadPercent);
        Assert.Equal(1, row.QuietKitchenDiscountCount);
    }

    [Fact]
    public async Task R2_keeps_inactive_hubs_visible_for_history()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        database.Hub.IsActive = false;
        await database.Context.SaveChangesAsync();
        var service = new HubUtilizationReportService(database.Context);

        var report = await service.BuildAsync(new DateOnly(2026, 11, 15), new DateOnly(2026, 11, 15));

        Assert.Contains(report.Hubs, x => x.HubId == database.Hub.HubId && !x.IsActive);
    }

    [Fact]
    public async Task R2_rejects_end_date_before_start_date()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var service = new HubUtilizationReportService(database.Context);

        await Assert.ThrowsAsync<DomainException>(() => service.BuildAsync(
            new DateOnly(2026, 11, 16), new DateOnly(2026, 11, 15)));
    }
}
