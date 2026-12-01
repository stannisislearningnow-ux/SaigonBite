using System.Data;
using Microsoft.EntityFrameworkCore;
using SaigonBite.Web.Data;
using SaigonBite.Web.Data.Entities;
using SaigonBite.Web.Models;

namespace SaigonBite.Web.Services;

public sealed record BasketItemCommand(int MenuItemId, int Quantity);
public sealed record CreateOrderCommand(
    int HubId,
    string DeliveryAddress,
    decimal DistanceKm,
    string? DeliveryNote,
    string? VoucherCode,
    string PaymentMethod,
    IReadOnlyList<BasketItemCommand> Lines,
    bool SimulatePaymentFailure = false);
public sealed record OrderCreatedResult(int OrderId, string OrderNumber, decimal Total);

public sealed class OrderService
{
    private readonly SaigonBiteContext _db;
    private readonly PricingService _pricing;
    private readonly PaymentStrategyFactory _payments;

    public OrderService(SaigonBiteContext db, PricingService pricing, PaymentStrategyFactory payments)
    {
        _db = db;
        _pricing = pricing;
        _payments = payments;
    }

    public async Task<PriceBreakdown> PreviewAsync(
        int customerId, string customerRole, int hubId, decimal distanceKm,
        string? voucherCode, IReadOnlyList<BasketItemCommand> lines, CancellationToken ct = default)
    {
        if (customerRole is not ("LocalCustomer" or "ForeignTourist"))
            throw new DomainException("Only customers can preview an order.");
        if (lines is null || lines.Count is < 1 or > 30 || lines.Any(x => x.Quantity is < 1 or > 20))
            throw new DomainException("An order must contain 1-30 lines and each quantity must be 1-20 (BR12).");
        if (lines.Select(x => x.MenuItemId).Distinct().Count() != lines.Count)
            throw new DomainException("The basket must contain one consolidated line per menu item.");

        var hub = await _db.Set<Hub>().SingleOrDefaultAsync(h => h.HubId == hubId && h.IsActive, ct)
            ?? throw new DomainException("The selected hub is unavailable.");
        var activeOrders = await _db.Set<Order>().CountAsync(o =>
            o.HubId == hubId && (o.Status == "Confirmed" || o.Status == "Preparing"), ct);
        var load = (decimal)activeOrders / hub.Capacity;
        if (load >= 0.90m)
            throw new DomainException("This kitchen is at 90% capacity or above. Please choose another hub (BR8).");

        var items = await LoadEligibleItemsAsync(hubId, lines.Select(x => x.MenuItemId).ToList(), ct);
        if (items.Count != lines.Count)
            throw new DomainException("One or more items are unavailable or not operated by this hub (BR12).");

        var placedAt = VietnamTime.Now();
        var voucher = await ReadVoucherAsync(voucherCode, ct);
        return _pricing.Calculate(new PricingInput(
            lines.Select(x =>
            {
                var item = items.Single(m => m.MenuItemId == x.MenuItemId);
                return new PricingLine(item.Name, item.Price, x.Quantity);
            }).ToList(),
            distanceKm, load, await ReadRainFlagAsync(ct), placedAt, voucher));
    }

    public async Task<OrderCreatedResult> PlaceAsync(
        int customerId, string customerRole, CreateOrderCommand command, CancellationToken ct = default)
    {
        if (customerRole is not ("LocalCustomer" or "ForeignTourist"))
            throw new DomainException("Only customers can place an order.");
        if (string.IsNullOrWhiteSpace(command.DeliveryAddress))
            throw new DomainException("A delivery address is required.");
        if (command.Lines is null || command.Lines.Count is < 1 or > 30)
            throw new DomainException("An order must contain between 1 and 30 lines (BR12).");
        if (command.Lines.Any(x => x.Quantity is < 1 or > 20))
            throw new DomainException("Each line quantity must be between 1 and 20 (BR12).");
        if (command.Lines.Select(x => x.MenuItemId).Distinct().Count() != command.Lines.Count)
            throw new DomainException("The basket must contain one consolidated line per menu item.");

        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        var customer = await _db.Set<User>().SingleOrDefaultAsync(
            u => u.UserId == customerId && u.IsActive && u.Role == customerRole, ct);
        if (customer is null) throw new DomainException("Your customer account is inactive or unavailable.");

        var hub = await _db.Set<Hub>().SingleOrDefaultAsync(h =>
            h.HubId == command.HubId && h.IsActive, ct);
        if (hub is null) throw new DomainException("The selected hub is unavailable.");

        // BR8: only Confirmed or Preparing orders count; the new order is not included.
        var activeOrders = await _db.Set<Order>().CountAsync(o =>
            o.HubId == hub.HubId && (o.Status == "Confirmed" || o.Status == "Preparing"), ct);
        var loadSnapshot = (decimal)activeOrders / hub.Capacity;
        if (loadSnapshot >= 0.90m)
            throw new DomainException("This kitchen is at 90% capacity or above. Please choose another hub (BR8).");

        var menuItems = await LoadEligibleItemsAsync(command.HubId, command.Lines.Select(x => x.MenuItemId).ToList(), ct);
        if (menuItems.Count != command.Lines.Count)
            throw new DomainException("One or more items are unavailable or are not sold by this hub (BR12).");

        var placedAt = VietnamTime.Now();
        var rainSnapshot = await ReadRainFlagAsync(ct);
        var voucher = await ReadVoucherAsync(command.VoucherCode, ct);

        var priceLines = command.Lines.Select(line =>
        {
            var item = menuItems.Single(m => m.MenuItemId == line.MenuItemId);
            return new PricingLine(item.Name, item.Price, line.Quantity);
        }).ToList();

        var quote = _pricing.Calculate(new PricingInput(
            priceLines, command.DistanceKm, loadSnapshot, rainSnapshot, placedAt, voucher));

        var paymentStrategy = _payments.GetStrategy(customerRole, command.PaymentMethod, quote.RoundedTotal);
        var orderNumber = $"SB-{placedAt:yyMMddHHmm}-{Guid.NewGuid():N}"[..24];
        if (command.SimulatePaymentFailure && string.Equals(
            command.PaymentMethod, "Cash on Delivery", StringComparison.OrdinalIgnoreCase))
            throw new DomainException("Failure simulation is for online payment methods only. Select an online method to demonstrate a decline.");

        var paymentResult = await paymentStrategy.ProcessAsync(
            quote.RoundedTotal, orderNumber, ct, command.SimulatePaymentFailure);
        if (!paymentResult.Succeeded)
            throw new DomainException(paymentResult.Message ?? "The simulated payment was declined. No order was saved; retry or choose another method.");

        var order = new Order
        {
            OrderNumber = orderNumber,
            CustomerId = customerId,
            HubId = hub.HubId,
            VoucherId = voucher?.VoucherId,
            PlacedAt = placedAt,
            Status = "Placed",
            DeliveryAddress = command.DeliveryAddress.Trim(),
            DeliveryNote = command.DeliveryNote?.Trim(),
            DistanceKm = command.DistanceKm,
            LoadSnapshot = loadSnapshot,
            RainSnapshot = rainSnapshot,
            Subtotal = quote.Subtotal,
            QuietKitchenDiscount = quote.QuietKitchenDiscount,
            VoucherDiscount = quote.VoucherDiscount,
            FoodTotal = quote.FoodTotal,
            DeliveryFee = quote.DeliveryFee,
            RushSurcharge = quote.RushSurcharge,
            RainSurcharge = quote.RainSurcharge,
            RoundedTotal = quote.RoundedTotal,
            PaymentMethod = command.PaymentMethod,
            VoucherCodeSnapshot = voucher?.Code,
            VoucherTypeSnapshot = voucher?.Type,
            VoucherValueSnapshot = voucher?.Value,
            VoucherMaxSnapshot = voucher?.MaxDiscount,
            VoucherMinSnapshot = voucher?.MinSubtotal,
            VoucherValidFromSnapshot = voucher?.ValidFrom,
            VoucherValidToSnapshot = voucher?.ValidTo,
            VoucherActiveSnapshot = voucher?.IsActive
        };

        _db.Set<Order>().Add(order);
        await _db.SaveChangesAsync(ct);

        foreach (var line in command.Lines)
        {
            var item = menuItems.Single(m => m.MenuItemId == line.MenuItemId);
            _db.Set<OrderLine>().Add(new OrderLine
            {
                OrderId = order.OrderId,
                MenuItemId = item.MenuItemId,
                ItemNameSnapshot = item.Name,
                CategorySnapshot = item.Category,
                UnitPriceSnapshot = item.Price,
                Quantity = line.Quantity,
                LineTotal = item.Price * line.Quantity
            });
        }

        _db.Set<Payment>().Add(new Payment
        {
            OrderId = order.OrderId,
            Method = command.PaymentMethod,
            Amount = quote.RoundedTotal,
            Status = paymentResult.Status,
            MockReference = paymentResult.Reference,
            PaidAt = paymentResult.Status == "AUTHORIZED" ? placedAt : null,
            RefundedAmount = 0m
        });

        _db.Set<OrderStatusHistory>().Add(new OrderStatusHistory
        {
            OrderId = order.OrderId,
            FromStatus = null,
            ToStatus = "Placed",
            ChangedByUserId = customerId,
            ChangedAt = placedAt,
            Reason = "Customer placed the order.",
            CashConfirmed = false
        });

        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return new OrderCreatedResult(order.OrderId, order.OrderNumber, order.RoundedTotal);
    }

    public async Task EditPlacedOrderAsync(
        int customerId, int orderId, IReadOnlyList<BasketItemCommand> lines,
        CancellationToken ct = default)
    {
        if (lines is null || lines.Count is < 1 or > 30 || lines.Any(x => x.Quantity is < 1 or > 20))
            throw new DomainException("An order must have 1-30 lines and each quantity must be 1-20 (BR12).");
        if (lines.Select(x => x.MenuItemId).Distinct().Count() != lines.Count)
            throw new DomainException("The basket must contain one consolidated line per menu item.");

        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var order = await _db.Set<Order>().SingleOrDefaultAsync(o =>
            o.OrderId == orderId && o.CustomerId == customerId, ct);
        if (order is null) throw new DomainException("Order not found.");
        if (order.Status != "Placed")
            throw new DomainException("Items can be edited only while the order is Placed (BR17).");

        var items = await LoadEligibleItemsAsync(order.HubId, lines.Select(x => x.MenuItemId).ToList(), ct);
        if (items.Count != lines.Count)
            throw new DomainException("One or more selected items are unavailable or not operated by this hub (BR12).");

        // BR17: reuse the order's original timestamp, hub-load snapshot and rain snapshot.
        // Voucher terms are also snapshotted so a later admin edit cannot rewrite an existing order.
        VoucherTerms? voucher = null;
        if (order.VoucherId.HasValue)
        {
            if (order.VoucherCodeSnapshot is null || order.VoucherTypeSnapshot is null ||
                !order.VoucherValidFromSnapshot.HasValue || !order.VoucherValidToSnapshot.HasValue ||
                !order.VoucherActiveSnapshot.HasValue)
                throw new DomainException("This order is missing its voucher snapshot; ask an administrator to review it.");

            voucher = new VoucherTerms(
                order.VoucherId, order.VoucherCodeSnapshot, order.VoucherTypeSnapshot,
                order.VoucherValueSnapshot ?? 0m, order.VoucherMaxSnapshot ?? 0m,
                order.VoucherMinSnapshot ?? 0m, order.VoucherValidFromSnapshot.Value,
                order.VoucherValidToSnapshot.Value, order.VoucherActiveSnapshot.Value);
        }

        var quote = _pricing.Calculate(new PricingInput(
            lines.Select(x =>
            {
                var item = items.Single(m => m.MenuItemId == x.MenuItemId);
                return new PricingLine(item.Name, item.Price, x.Quantity);
            }).ToList(),
            order.DistanceKm, order.LoadSnapshot, order.RainSnapshot, order.PlacedAt, voucher));

        var paymentStrategy = _payments.GetStrategy(
            (await _db.Set<User>().SingleAsync(u => u.UserId == customerId, ct)).Role,
            order.PaymentMethod, quote.RoundedTotal);
        var paymentResult = await paymentStrategy.ProcessAsync(quote.RoundedTotal, order.OrderNumber, ct);
        if (!paymentResult.Succeeded)
            throw new DomainException("The simulated payment update failed. Your original order was not changed.");

        var oldLines = await _db.Set<OrderLine>().Where(x => x.OrderId == orderId).ToListAsync(ct);
        _db.Set<OrderLine>().RemoveRange(oldLines);

        foreach (var line in lines)
        {
            var item = items.Single(m => m.MenuItemId == line.MenuItemId);
            _db.Set<OrderLine>().Add(new OrderLine
            {
                OrderId = orderId,
                MenuItemId = item.MenuItemId,
                ItemNameSnapshot = item.Name,
                CategorySnapshot = item.Category,
                UnitPriceSnapshot = item.Price,
                Quantity = line.Quantity,
                LineTotal = item.Price * line.Quantity
            });
        }

        order.Subtotal = quote.Subtotal;
        order.QuietKitchenDiscount = quote.QuietKitchenDiscount;
        order.VoucherDiscount = quote.VoucherDiscount;
        order.FoodTotal = quote.FoodTotal;
        order.DeliveryFee = quote.DeliveryFee;
        order.RushSurcharge = quote.RushSurcharge;
        order.RainSurcharge = quote.RainSurcharge;
        order.RoundedTotal = quote.RoundedTotal;

        var payment = await _db.Set<Payment>().SingleOrDefaultAsync(p => p.OrderId == orderId, ct);
        if (payment is not null)
        {
            payment.Amount = quote.RoundedTotal;
            payment.Status = paymentResult.Status;
            payment.MockReference = paymentResult.Reference;
            payment.PaidAt = paymentResult.Status == "AUTHORIZED" ? VietnamTime.Now() : null;
        }

        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task<bool> IsCustomerOrderAsync(int customerId, int orderId, CancellationToken ct = default)
        => await _db.Set<Order>().AnyAsync(o => o.OrderId == orderId && o.CustomerId == customerId, ct);

    public async Task<List<MenuItem>> LoadEligibleItemsAsync(
        int hubId, IReadOnlyCollection<int> itemIds, CancellationToken ct = default)
    {
        // A hub can only sell items from brands that are both linked to the hub and active.
        var brandIds = await (from hubBrand in _db.Set<HubBrand>()
                              join brand in _db.Set<Brand>() on hubBrand.BrandId equals brand.BrandId
                              where hubBrand.HubId == hubId && brand.IsActive
                              select hubBrand.BrandId).ToListAsync(ct);

        return await _db.Set<MenuItem>().Where(m =>
            itemIds.Contains(m.MenuItemId) &&
            brandIds.Contains(m.BrandId) &&
            m.IsActive && m.IsAvailable).ToListAsync(ct);
    }

    private async Task<bool> ReadRainFlagAsync(CancellationToken ct)
    {
        var setting = await _db.Set<SystemSetting>()
            .SingleOrDefaultAsync(s => s.SettingKey == "HeavyRain", ct);
        return setting is not null && bool.TryParse(setting.SettingValue, out var flag) && flag;
    }

    private async Task<VoucherTerms?> ReadVoucherAsync(string? code, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        var voucher = await _db.Set<Voucher>().SingleOrDefaultAsync(v =>
            v.Code == code.Trim().ToUpper() && v.IsActive, ct);
        if (voucher is null)
            throw new DomainException("The voucher code is not active or does not exist.");
        return new VoucherTerms(voucher.VoucherId, voucher.Code, voucher.Type,
            voucher.Value, voucher.MaxDiscount, voucher.MinSubtotal,
            voucher.ValidFrom, voucher.ValidTo, voucher.IsActive);
    }
}
