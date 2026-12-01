namespace SaigonBite.Web.Models;

public sealed record PricingLine(string Name, decimal UnitPrice, int Quantity);

public sealed record VoucherTerms(
    int? VoucherId,
    string Code,
    string Type,
    decimal Value,
    decimal MaxDiscount,
    decimal MinSubtotal,
    DateTimeOffset ValidFrom,
    DateTimeOffset ValidTo,
    bool IsActive);

public sealed record PricingInput(
    IReadOnlyList<PricingLine> Lines,
    decimal DistanceKm,
    decimal HubLoadSnapshot,
    bool RainSnapshot,
    DateTimeOffset PlacedAt,
    VoucherTerms? Voucher);

public sealed record PriceBreakdown(
    decimal Subtotal,
    decimal QuietKitchenDiscount,
    decimal VoucherDiscount,
    decimal FoodTotal,
    decimal DeliveryFee,
    decimal RushSurcharge,
    decimal RainSurcharge,
    decimal RawTotal,
    decimal RoundedTotal,
    bool FreeDelivery,
    bool QuietKitchenApplied);
