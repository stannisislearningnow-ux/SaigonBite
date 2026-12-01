namespace SaigonBite.Web.Data.Entities;

public sealed class Payment
{
    public int PaymentId { get; set; }
    public int OrderId { get; set; }
    public string Method { get; set; } = "";
    public decimal Amount { get; set; }
    public string Status { get; set; } = "";
    public string? MockReference { get; set; }
    public DateTimeOffset? PaidAt { get; set; }
    public decimal RefundedAmount { get; set; }
}
