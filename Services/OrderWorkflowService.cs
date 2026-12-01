using System.Data;
using Microsoft.EntityFrameworkCore;
using SaigonBite.Web.Data;
using SaigonBite.Web.Data.Entities;

namespace SaigonBite.Web.Services;

/// <summary>
/// Enforces BR15/BR16/BR14 in the service layer. The UI never decides whether
/// a transition is legal; every transition request is validated here.
/// </summary>
public sealed class OrderWorkflowService
{
    private readonly SaigonBiteContext _db;
    public OrderWorkflowService(SaigonBiteContext db) => _db = db;

    public async Task ChangeStateAsync(
        int orderId,
        int actorId,
        string actorRole,
        string targetStatus,
        string? reason = null,
        bool cashConfirmed = false,
        CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        var order = await _db.Set<Order>().SingleOrDefaultAsync(o => o.OrderId == orderId, ct);
        if (order is null) throw new DomainException("Order not found.");

        var actor = await _db.Set<User>().SingleOrDefaultAsync(u => u.UserId == actorId && u.IsActive, ct);
        if (actor is null || actor.Role != actorRole)
            throw new DomainException("The signed-in account is not active or its role is invalid.");

        var from = order.Status;
        var allowed = false;
        var now = VietnamTime.Now();

        switch ((from, targetStatus, actorRole))
        {
            case ("Placed", "Confirmed", "KitchenStaff"):
                allowed = await IsKitchenStaffForHubAsync(actorId, order.HubId, ct);
                break;

            case ("Placed", "Cancelled", "LocalCustomer"):
            case ("Placed", "Cancelled", "ForeignTourist"):
                allowed = order.CustomerId == actorId;
                break;

            case ("Placed", "Cancelled", "KitchenStaff"):
                allowed = await IsKitchenStaffForHubAsync(actorId, order.HubId, ct);
                if (string.IsNullOrWhiteSpace(reason))
                    throw new DomainException("Kitchen Staff must provide a rejection reason (BR16).");
                break;

            case ("Confirmed", "Preparing", "KitchenStaff"):
            case ("Preparing", "Ready", "KitchenStaff"):
                allowed = await IsKitchenStaffForHubAsync(actorId, order.HubId, ct);
                break;

            case ("Confirmed", "Cancelled", "LocalCustomer"):
            case ("Confirmed", "Cancelled", "ForeignTourist"):
                allowed = order.CustomerId == actorId;
                break;

            case ("Confirmed", "Cancelled", "SystemAdmin"):
                allowed = true;
                break;

            case ("Ready", "Out for Delivery", "Shipper"):
                allowed = order.AssignedShipperId == actorId;
                if (!order.AssignedShipperId.HasValue)
                    throw new DomainException("A shipper must be assigned before dispatch (A-01).");
                break;

            case ("Out for Delivery", "Delivered", "Shipper"):
                allowed = order.AssignedShipperId == actorId;
                if (order.PaymentMethod == "Cash on Delivery" && !cashConfirmed)
                    throw new DomainException("The shipper must confirm COD cash collection before Delivered (BR14).");
                break;

            case ("Out for Delivery", "Failed", "Shipper"):
                allowed = order.AssignedShipperId == actorId;
                if (string.IsNullOrWhiteSpace(reason))
                    throw new DomainException("A failure reason is required when the customer is unreachable.");
                break;
        }

        if (!allowed)
            throw new DomainException($"Transition {from} → {targetStatus} is not permitted for this actor (BR15/BR16).");

        order.Status = targetStatus;
        if (targetStatus == "Delivered" && order.PaymentMethod == "Cash on Delivery")
        {
            order.CashConfirmed = true;
            var cashPayment = await _db.Set<Payment>().SingleOrDefaultAsync(p => p.OrderId == orderId, ct);
            if (cashPayment is not null)
            {
                cashPayment.Status = "COLLECTED";
                cashPayment.PaidAt = now;
            }
        }

        if (targetStatus == "Cancelled")
        {
            var payment = await _db.Set<Payment>().SingleOrDefaultAsync(p => p.OrderId == orderId, ct);
            if (payment is not null)
            {
                if (payment.Method != "Cash on Delivery")
                {
                    // Tier 2: full simulated refund, not an external payment-gateway refund.
                    payment.Status = "REFUNDED";
                    payment.RefundedAmount = payment.Amount;
                }
                else
                {
                    payment.Status = "CANCELLED";
                }
            }
        }

        _db.Set<OrderStatusHistory>().Add(new OrderStatusHistory
        {
            OrderId = order.OrderId,
            FromStatus = from,
            ToStatus = targetStatus,
            ChangedByUserId = actorId,
            ChangedAt = now,
            Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim(),
            CashConfirmed = cashConfirmed
        });

        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task AssignShipperAsync(int orderId, int adminId, int shipperId, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var admin = await _db.Set<User>().SingleOrDefaultAsync(
            u => u.UserId == adminId && u.Role == "SystemAdmin" && u.IsActive, ct);
        if (admin is null) throw new DomainException("Only an active System Admin can assign a shipper.");

        var order = await _db.Set<Order>().SingleOrDefaultAsync(o => o.OrderId == orderId, ct);
        if (order is null) throw new DomainException("Order not found.");
        if (order.Status != "Ready")
            throw new DomainException("A shipper can be assigned only after the order is Ready (A-01).");

        var shipper = await _db.Set<User>().SingleOrDefaultAsync(
            u => u.UserId == shipperId && u.Role == "Shipper" && u.IsActive, ct);
        if (shipper is null) throw new DomainException("Choose an active Shipper account.");

        order.AssignedShipperId = shipperId;
        // Same-state audit event records assignment without inventing a state transition.
        _db.Set<OrderStatusHistory>().Add(new OrderStatusHistory
        {
            OrderId = orderId,
            FromStatus = "Ready",
            ToStatus = "Ready",
            ChangedByUserId = adminId,
            ChangedAt = VietnamTime.Now(),
            Reason = $"Shipper assigned: {shipper.DisplayName} (user {shipperId}).",
            CashConfirmed = false
        });

        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    private async Task<bool> IsKitchenStaffForHubAsync(int userId, int hubId, CancellationToken ct)
    {
        return await _db.Set<KitchenStaffProfile>()
            .AnyAsync(x => x.UserId == userId && x.HubId == hubId, ct);
    }
}
