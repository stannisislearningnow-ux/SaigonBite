namespace SaigonBite.Web.Data.Entities;

public sealed class Voucher
{
    public int VoucherId { get; set; }
    public string Code { get; set; } = "";
    public string Type { get; set; } = "";
    public decimal Value { get; set; }
    public decimal MaxDiscount { get; set; }
    public decimal MinSubtotal { get; set; }
    public DateTimeOffset ValidFrom { get; set; }
    public DateTimeOffset ValidTo { get; set; }
    public bool IsActive { get; set; }
}
