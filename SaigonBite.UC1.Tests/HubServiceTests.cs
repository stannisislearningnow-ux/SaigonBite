using Microsoft.EntityFrameworkCore;
using SaigonBite.Web.Models;
using SaigonBite.Web.Services;
using Xunit;

namespace SaigonBite.UC1.Tests;

public sealed class HubServiceTests
{
    [Fact]
    public async Task Create_saves_active_hub_and_assigned_brands()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var brand = await database.Context.Brands.SingleAsync();
        var service = new HubService(database.Context);

        var id = await service.CreateAsync(new HubUpsertCommand(
            "Binh Thanh Hub", "Binh Thanh", "10 Test Road", 20, [brand.BrandId]));

        var saved = await database.Context.Hubs.SingleAsync(x => x.HubId == id);
        Assert.True(saved.IsActive);
        Assert.Equal(20, saved.Capacity);
        Assert.Contains(await database.Context.HubBrands.ToListAsync(), x =>
            x.HubId == id && x.BrandId == brand.BrandId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Create_rejects_non_positive_capacity(int capacity)
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var service = new HubService(database.Context);
        var originalHubCount = await database.Context.Hubs.CountAsync();

        await Assert.ThrowsAsync<DomainException>(() => service.CreateAsync(new HubUpsertCommand(
            "Invalid Hub", "District 1", "Address", capacity, Array.Empty<int>())));

        Assert.Equal(originalHubCount, await database.Context.Hubs.CountAsync());
    }

    [Fact]
    public async Task Current_load_counts_only_confirmed_and_preparing_orders()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        await database.AddOrderAsync("Confirmed");
        await database.AddOrderAsync("Preparing");
        await database.AddOrderAsync("Placed");
        await database.AddOrderAsync("Ready");
        var service = new HubService(database.Context);

        var hub = Assert.Single(await service.GetAllAsync());

        Assert.Equal(2, hub.ActiveOrderCount);
        Assert.Equal(20m, hub.CurrentLoadPercent);
        Assert.True(hub.AcceptingOrders);
    }

    [Fact]
    public async Task Load_below_ninety_percent_still_accepts_orders()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        database.Hub.Capacity = 100;
        await database.Context.SaveChangesAsync();
        for (var i = 0; i < 89; i++) await database.AddOrderAsync("Confirmed");
        var service = new HubService(database.Context);

        var hub = Assert.Single(await service.GetAllAsync());

        Assert.Equal(89m, hub.CurrentLoadPercent);
        Assert.True(hub.AcceptingOrders);
    }

    [Fact]
    public async Task Load_at_ninety_percent_blocks_new_orders()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        for (var i = 0; i < 9; i++) await database.AddOrderAsync("Confirmed");
        var service = new HubService(database.Context);

        var hub = Assert.Single(await service.GetAllAsync());

        Assert.Equal(90m, hub.CurrentLoadPercent);
        Assert.False(hub.AcceptingOrders);
        Assert.Equal("Capacity blocked", hub.StatusLabel);
    }

    [Fact]
    public async Task New_capacity_recalculates_live_load_without_changing_order_snapshot()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var order = await database.AddOrderAsync("Confirmed");
        order.LoadSnapshot = 0.25m;
        await database.Context.SaveChangesAsync();
        var service = new HubService(database.Context);

        await service.UpdateAsync(database.Hub.HubId, new HubUpsertCommand(
            database.Hub.Name, database.Hub.District, database.Hub.Address, 2, Array.Empty<int>()));

        var refreshed = Assert.Single(await service.GetAllAsync());
        Assert.Equal(50m, refreshed.CurrentLoadPercent);
        Assert.Equal(0.25m, (await database.Context.Orders.SingleAsync(x => x.OrderId == order.OrderId)).LoadSnapshot);
    }

    [Fact]
    public async Task Deactivation_preserves_order_and_brand_references()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var brandLink = await database.Context.HubBrands.SingleAsync();
        var order = await database.AddOrderAsync("Preparing");
        var service = new HubService(database.Context);

        await service.DeactivateAsync(database.Hub.HubId);

        var hub = await database.Context.Hubs.SingleAsync(x => x.HubId == database.Hub.HubId);
        Assert.False(hub.IsActive);
        Assert.True(await database.Context.HubBrands.AnyAsync(x =>
            x.HubId == brandLink.HubId && x.BrandId == brandLink.BrandId));
        Assert.True(await database.Context.Orders.AnyAsync(x => x.OrderId == order.OrderId));
        Assert.False(Assert.Single(await service.GetAllAsync()).AcceptingOrders);
    }

    [Fact]
    public async Task Create_rejects_inactive_brand_assignment()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var brand = await database.Context.Brands.SingleAsync();
        brand.IsActive = false;
        await database.Context.SaveChangesAsync();
        var service = new HubService(database.Context);

        await Assert.ThrowsAsync<DomainException>(() => service.CreateAsync(new HubUpsertCommand(
            "New Hub", "District 1", "Address", 10, [brand.BrandId])));
    }
}
