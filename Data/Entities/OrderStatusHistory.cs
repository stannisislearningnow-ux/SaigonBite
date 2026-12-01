namespace SaigonBite.Web.Data.Entities;

public sealed class OrderStatusHistory
{
    public int StatusHistoryId { get; set; }
    public int OrderId { get; set; }
    public string? FromStatus { get; set; }
    public string ToStatus { get; set; } = "";
    public int ChangedByUserId { get; set; }
    public DateTimeOffset ChangedAt { get; set; }
    public string? Reason { get; set; }
    public bool CashConfirmed { get; set; }
}
