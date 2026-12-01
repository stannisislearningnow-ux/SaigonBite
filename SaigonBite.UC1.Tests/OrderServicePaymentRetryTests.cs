using Microsoft.EntityFrameworkCore;
using SaigonBite.Web.Services;
using Xunit;

namespace SaigonBite.UC1.Tests;

public sealed class OrderServicePaymentRetryTests
{
    [Fact]
    public async Task Declined_online_payment_does_not_create_order_and_customer_can_retry()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var service = new OrderService(
            database.Context,
            new PricingService(),
            new PaymentStrategyFactory());

        var failedAttempt = new CreateOrderCommand(
            database.Hub.HubId,
            "1 Test Street, Ho Chi Minh City",
            2m,
            "Call on arrival",
            null,
            "MoMo",
            [new BasketItemCommand(database.MenuItem.MenuItemId, 1)],
            SimulatePaymentFailure: true);

        var failure = await Assert.ThrowsAsync<DomainException>(() => service.PlaceAsync(
            database.Customer.UserId, "LocalCustomer", failedAttempt));

        Assert.True(failure.Message.Contains("No order was created", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(0, await database.Context.Orders.CountAsync());
        Assert.Equal(0, await database.Context.Payments.CountAsync());

        var retry = await service.PlaceAsync(
            database.Customer.UserId,
            "LocalCustomer",
            failedAttempt with { SimulatePaymentFailure = false });

        var savedOrder = await database.Context.Orders.SingleAsync(x => x.OrderId == retry.OrderId);
        var savedPayment = await database.Context.Payments.SingleAsync(x => x.OrderId == retry.OrderId);
        Assert.Equal("Placed", savedOrder.Status);
        Assert.Equal("AUTHORIZED", savedPayment.Status);
        Assert.Equal(1, await database.Context.OrderLines.CountAsync(x => x.OrderId == retry.OrderId));
    }

    [Fact]
    public async Task Failure_simulation_cannot_be_applied_to_cash_on_delivery()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var service = new OrderService(
            database.Context,
            new PricingService(),
            new PaymentStrategyFactory());
        var command = new CreateOrderCommand(
            database.Hub.HubId,
            "1 Test Street, Ho Chi Minh City",
            2m,
            null,
            null,
            "Cash on Delivery",
            [new BasketItemCommand(database.MenuItem.MenuItemId, 1)],
            SimulatePaymentFailure: true);

        await Assert.ThrowsAsync<DomainException>(() => service.PlaceAsync(
            database.Customer.UserId, "LocalCustomer", command));
        Assert.Empty(await database.Context.Orders.ToListAsync());
    }
}
