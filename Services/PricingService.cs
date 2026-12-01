using SaigonBite.Web.Models;

namespace SaigonBite.Web.Services;

/// <summary>
/// Implements BR1-BR11. This class has no database or MVC dependencies so its
/// results can be tested deterministically (NFR1, NFR5).
/// </summary>
public sealed class PricingService
{
    public PriceBreakdown Calculate(PricingInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (input.Lines is null || input.Lines.Count is < 1 or > 30)
            throw new DomainException("An order must contain between 1 and 30 lines (BR12).");
        if (input.Lines.Any(x => x.Quantity is < 1 or > 20))
            throw new DomainException("Each line quantity must be between 1 and 20 (BR12).");
        if (input.Lines.Any(x => x.UnitPrice < 0))
            throw new DomainException("A menu item price cannot be negative.");
        if (input.DistanceKm < 0 || input.DistanceKm > 8.0m)
            throw new DomainException("Delivery coverage is limited to 8.0 km (BR2).");
        if (input.HubLoadSnapshot < 0)
            throw new DomainException("Hub load snapshot cannot be negative.");

        // BR10 step 1: subtotal before any discount.
        var subtotal = input.Lines.Sum(x => x.UnitPrice * x.Quantity);
        if (subtotal < 50_000m)
            throw new DomainException("The pre-discount subtotal must be at least VND 50,000 (BR1).");

        // BR10 step 2 / BR7: 10% of S only when the placement snapshot is <30%.
        var quietDiscount = input.HubLoadSnapshot < 0.30m ? subtotal * 0.10m : 0m;
        var afterQuiet = subtotal - quietDiscount;

        // BR10 step 3 / BR9: voucher minimum is checked against S, discount against S-Q.
        var voucherDiscount = 0m;
        if (input.Voucher is not null)
        {
            var v = input.Voucher;
            if (!v.IsActive || input.PlacedAt < v.ValidFrom || input.PlacedAt > v.ValidTo)
                throw new DomainException("The voucher is inactive or outside its validity dates (BR9).");
            if (subtotal < v.MinSubtotal)
                throw new DomainException("The order does not meet this voucher's minimum subtotal (BR9).");

            voucherDiscount = v.Type.ToUpperInvariant() switch
            {
                "PERCENT" => Math.Min(afterQuiet * v.Value / 100m, v.MaxDiscount),
                "FIXED" => Math.Min(v.Value, afterQuiet),
                _ => throw new DomainException("Unsupported voucher type. Use PERCENT or FIXED.")
            };
            voucherDiscount = Math.Max(0m, voucherDiscount);
        }

        // BR10 step 4.
        var foodTotal = subtotal - quietDiscount - voucherDiscount;

        // BR10 step 5 / BR3 / BR6.
        var freeDelivery = subtotal >= 300_000m;
        var deliveryFee = freeDelivery ? 0m : CalculateDeliveryFee(input.DistanceKm);

        // BR10 step 6 / BR4. The end boundary of each interval is exclusive.
        var time = input.PlacedAt.TimeOfDay;
        var rushPeriod = (time >= new TimeSpan(11, 0, 0) && time < new TimeSpan(13, 0, 0))
                      || (time >= new TimeSpan(17, 30, 0) && time < new TimeSpan(19, 30, 0));
        var rush = freeDelivery || !rushPeriod ? 0m : deliveryFee * 0.20m;

        // BR10 step 7 / BR5. Rain surcharge remains even for free delivery.
        var rain = input.RainSnapshot ? 10_000m : 0m;

        // BR10 step 8-9 / BR11. Round once, half up, at the end.
        var raw = foodTotal + deliveryFee + rush + rain;
        var rounded = Math.Floor(raw / 1_000m + 0.5m) * 1_000m;

        return new PriceBreakdown(
            subtotal, quietDiscount, voucherDiscount, foodTotal,
            deliveryFee, rush, rain, raw, rounded, freeDelivery,
            input.HubLoadSnapshot < 0.30m);
    }

    public static decimal CalculateDeliveryFee(decimal distanceKm)
    {
        if (distanceKm < 0 || distanceKm > 8.0m)
            throw new DomainException("Delivery coverage is limited to 8.0 km (BR2).");

        if (distanceKm <= 2.0m) return 15_000m;
        if (distanceKm <= 5.0m)
            return 15_000m + 5_000m * Math.Ceiling(distanceKm - 2.0m);

        return 30_000m + 7_000m * Math.Ceiling(distanceKm - 5.0m);
    }
}
