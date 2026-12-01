using Microsoft.EntityFrameworkCore;
using SaigonBite.Web.Services;
using Xunit;

namespace SaigonBite.UC1.Tests;

public sealed class OrderWorkflowServiceTests
{
    [Fact]
    public async Task Kitchen_staff_can_confirm_a_placed_order_for_their_hub()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var order = await database.AddOrderAsync("Placed");
        var service = new OrderWorkflowService(database.Context);

        await service.ChangeStateAsync(
            order.OrderId, database.KitchenStaff.UserId, "KitchenStaff", "Confirmed");

        Assert.Equal("Confirmed", (await database.Context.Orders.SingleAsync(x => x.OrderId == order.OrderId)).Status);
        var history = await database.Context.OrderStatusHistories.SingleAsync(x => x.OrderId == order.OrderId);
        Assert.Equal("Placed", history.FromStatus);
        Assert.Equal("Confirmed", history.ToStatus);
    }

    [Fact]
    public async Task Shipper_cannot_confirm_a_placed_order()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var order = await database.AddOrderAsync("Placed");
        var service = new OrderWorkflowService(database.Context);

        await Assert.ThrowsAsync<DomainException>(() => service.ChangeStateAsync(
            order.OrderId, database.Shipper.UserId, "Shipper", "Confirmed"));

        Assert.Equal("Placed", (await database.Context.Orders.SingleAsync(x => x.OrderId == order.OrderId)).Status);
        Assert.Empty(await database.Context.OrderStatusHistories.Where(x => x.OrderId == order.OrderId).ToListAsync());
    }

    [Fact]
    public async Task Kitchen_rejection_of_placed_order_requires_a_reason()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var order = await database.AddOrderAsync("Placed");
        var service = new OrderWorkflowService(database.Context);

        await Assert.ThrowsAsync<DomainException>(() => service.ChangeStateAsync(
            order.OrderId, database.KitchenStaff.UserId, "KitchenStaff", "Cancelled"));

        Assert.Equal("Placed", (await database.Context.Orders.SingleAsync(x => x.OrderId == order.OrderId)).Status);
    }

    [Fact]
    public async Task Customer_cancellation_of_online_paid_placed_order_records_full_refund()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var order = await database.AddOrderAsync("Placed", "MoMo");
        var payment = await database.AddPaymentAsync(order);
        var service = new OrderWorkflowService(database.Context);

        await service.ChangeStateAsync(
            order.OrderId, database.Customer.UserId, "LocalCustomer", "Cancelled", "Customer changed mind.");

        var savedOrder = await database.Context.Orders.SingleAsync(x => x.OrderId == order.OrderId);
        var savedPayment = await database.Context.Payments.SingleAsync(x => x.PaymentId == payment.PaymentId);
        Assert.Equal("Cancelled", savedOrder.Status);
        Assert.Equal("REFUNDED", savedPayment.Status);
        Assert.Equal(savedPayment.Amount, savedPayment.RefundedAmount);
    }

    [Fact]
    public async Task Customer_cannot_cancel_after_order_reaches_preparing()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var order = await database.AddOrderAsync("Preparing", "MoMo");
        var service = new OrderWorkflowService(database.Context);

        await Assert.ThrowsAsync<DomainException>(() => service.ChangeStateAsync(
            order.OrderId, database.Customer.UserId, "LocalCustomer", "Cancelled"));

        Assert.Equal("Preparing", (await database.Context.Orders.SingleAsync(x => x.OrderId == order.OrderId)).Status);
    }

    [Fact]
    public async Task Cod_order_cannot_be_delivered_until_shipper_confirms_cash()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var order = await database.AddOrderAsync("Out for Delivery", "Cash on Delivery", database.Shipper.UserId);
        var payment = await database.AddPaymentAsync(order, "PENDING_CASH");
        var service = new OrderWorkflowService(database.Context);

        await Assert.ThrowsAsync<DomainException>(() => service.ChangeStateAsync(
            order.OrderId, database.Shipper.UserId, "Shipper", "Delivered"));

        var unchanged = await database.Context.Orders.SingleAsync(x => x.OrderId == order.OrderId);
        Assert.Equal("Out for Delivery", unchanged.Status);
        Assert.False(unchanged.CashConfirmed);

        await service.ChangeStateAsync(
            order.OrderId, database.Shipper.UserId, "Shipper", "Delivered", cashConfirmed: true);

        var delivered = await database.Context.Orders.SingleAsync(x => x.OrderId == order.OrderId);
        var collectedPayment = await database.Context.Payments.SingleAsync(x => x.PaymentId == payment.PaymentId);
        Assert.Equal("Delivered", delivered.Status);
        Assert.True(delivered.CashConfirmed);
        Assert.Equal("COLLECTED", collectedPayment.Status);
    }

    [Fact]
    public async Task Ready_order_cannot_be_dispatched_before_a_shipper_is_assigned()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var order = await database.AddOrderAsync("Ready");
        var service = new OrderWorkflowService(database.Context);

        await Assert.ThrowsAsync<DomainException>(() => service.ChangeStateAsync(
            order.OrderId, database.Shipper.UserId, "Shipper", "Out for Delivery"));

        Assert.Equal("Ready", (await database.Context.Orders.SingleAsync(x => x.OrderId == order.OrderId)).Status);
    }

    [Fact]
    public async Task Admin_can_assign_shipper_and_only_that_shipper_can_dispatch()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var order = await database.AddOrderAsync("Ready");
        var service = new OrderWorkflowService(database.Context);

        await service.AssignShipperAsync(order.OrderId, database.Admin.UserId, database.Shipper.UserId);

        var assigned = await database.Context.Orders.SingleAsync(x => x.OrderId == order.OrderId);
        Assert.Equal(database.Shipper.UserId, assigned.AssignedShipperId);
        await service.ChangeStateAsync(
            order.OrderId, database.Shipper.UserId, "Shipper", "Out for Delivery");
        Assert.Equal("Out for Delivery", (await database.Context.Orders.SingleAsync(x => x.OrderId == order.OrderId)).Status);
    }

    [Fact]
    public async Task Failed_delivery_requires_a_reason_and_preserves_out_for_delivery_status()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var order = await database.AddOrderAsync("Out for Delivery", "MoMo", database.Shipper.UserId);
        var service = new OrderWorkflowService(database.Context);

        await Assert.ThrowsAsync<DomainException>(() => service.ChangeStateAsync(
            order.OrderId, database.Shipper.UserId, "Shipper", "Failed"));

        Assert.Equal("Out for Delivery", (await database.Context.Orders.SingleAsync(x => x.OrderId == order.OrderId)).Status);
        await service.ChangeStateAsync(
            order.OrderId, database.Shipper.UserId, "Shipper", "Failed", "Customer did not answer the phone.");
        Assert.Equal("Failed", (await database.Context.Orders.SingleAsync(x => x.OrderId == order.OrderId)).Status);
    }

    [Fact]
    public async Task Kitchen_staff_can_prepare_and_mark_a_confirmed_order_ready()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var order = await database.AddOrderAsync("Confirmed");
        var service = new OrderWorkflowService(database.Context);

        await service.ChangeStateAsync(
            order.OrderId, database.KitchenStaff.UserId, "KitchenStaff", "Preparing");
        await service.ChangeStateAsync(
            order.OrderId, database.KitchenStaff.UserId, "KitchenStaff", "Ready");

        Assert.Equal("Ready", (await database.Context.Orders.SingleAsync(x => x.OrderId == order.OrderId)).Status);
        var history = await database.Context.OrderStatusHistories
            .Where(x => x.OrderId == order.OrderId).OrderBy(x => x.StatusHistoryId).ToListAsync();
        Assert.Equal(new[] { "Preparing", "Ready" }, history.Select(x => x.ToStatus));
    }

    [Fact]
    public async Task Kitchen_staff_can_reject_a_placed_order_when_a_reason_is_provided()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var order = await database.AddOrderAsync("Placed");
        var service = new OrderWorkflowService(database.Context);

        await service.ChangeStateAsync(
            order.OrderId, database.KitchenStaff.UserId, "KitchenStaff",
            "Cancelled", "Kitchen is temporarily unavailable.");

        Assert.Equal("Cancelled", (await database.Context.Orders.SingleAsync(x => x.OrderId == order.OrderId)).Status);
        var history = await database.Context.OrderStatusHistories.SingleAsync(x => x.OrderId == order.OrderId);
        Assert.Equal("Kitchen is temporarily unavailable.", history.Reason);
    }

    [Fact]
    public async Task Customer_can_cancel_confirmed_order_and_receive_full_simulated_refund()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var order = await database.AddOrderAsync("Confirmed", "VNPay");
        await database.AddPaymentAsync(order);
        var service = new OrderWorkflowService(database.Context);

        await service.ChangeStateAsync(
            order.OrderId, database.Customer.UserId, "LocalCustomer", "Cancelled", "Customer cancelled.");

        var payment = await database.Context.Payments.SingleAsync(x => x.OrderId == order.OrderId);
        Assert.Equal("Cancelled", (await database.Context.Orders.SingleAsync(x => x.OrderId == order.OrderId)).Status);
        Assert.Equal("REFUNDED", payment.Status);
        Assert.Equal(payment.Amount, payment.RefundedAmount);
    }

    [Fact]
    public async Task System_admin_can_cancel_a_confirmed_order()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var order = await database.AddOrderAsync("Confirmed", "Cash on Delivery");
        await database.AddPaymentAsync(order, "PENDING_CASH");
        var service = new OrderWorkflowService(database.Context);

        await service.ChangeStateAsync(
            order.OrderId, database.Admin.UserId, "SystemAdmin", "Cancelled", "Admin cancelled the order.");

        Assert.Equal("Cancelled", (await database.Context.Orders.SingleAsync(x => x.OrderId == order.OrderId)).Status);
        Assert.Equal("CANCELLED", (await database.Context.Payments.SingleAsync(x => x.OrderId == order.OrderId)).Status);
    }

}
