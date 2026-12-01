namespace SaigonBite.Web.Data.Entities;

public sealed class Order
{
    public int OrderId { get; set; }
    public string OrderNumber { get; set; } = "";
    public int CustomerId { get; set; }
    public int HubId { get; set; }
    public int? VoucherId { get; set; }
    public int? AssignedShipperId { get; set; }
    public DateTimeOffset PlacedAt { get; set; }
    public string Status { get; set; } = "";
    public string DeliveryAddress { get; set; } = "";
    public string? DeliveryNote { get; set; }
    public decimal DistanceKm { get; set; }
    public decimal LoadSnapshot { get; set; }
    public bool RainSnapshot { get; set; }
    public decimal Subtotal { get; set; }
    public decimal QuietKitchenDiscount { get; set; }
    public decimal VoucherDiscount { get; set; }
    public decimal FoodTotal { get; set; }
    public decimal DeliveryFee { get; set; }
    public decimal RushSurcharge { get; set; }
    public decimal RainSurcharge { get; set; }
    public decimal RoundedTotal { get; set; }
    public string PaymentMethod { get; set; } = "";
    public bool CashConfirmed { get; set; }
    public string? VoucherCodeSnapshot { get; set; }
    public string? VoucherTypeSnapshot { get; set; }
    public decimal? VoucherValueSnapshot { get; set; }
    public decimal? VoucherMaxSnapshot { get; set; }
    public decimal? VoucherMinSnapshot { get; set; }
    public DateTimeOffset? VoucherValidFromSnapshot { get; set; }
    public DateTimeOffset? VoucherValidToSnapshot { get; set; }
    public bool? VoucherActiveSnapshot { get; set; }
}
