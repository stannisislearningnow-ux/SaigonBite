namespace SaigonBite.Web.Data.Entities;

public sealed class OrderLine
{
    public int OrderLineId { get; set; }
    public int OrderId { get; set; }
    public int MenuItemId { get; set; }
    public string ItemNameSnapshot { get; set; } = "";
    public string CategorySnapshot { get; set; } = "";
    public decimal UnitPriceSnapshot { get; set; }
    public int Quantity { get; set; }
    public decimal LineTotal { get; set; }
}
