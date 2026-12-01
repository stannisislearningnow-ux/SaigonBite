namespace SaigonBite.Web.Data.Entities;

public sealed class MenuItem
{
    public int MenuItemId { get; set; }
    public int BrandId { get; set; }
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public bool IsAvailable { get; set; }
    public bool IsActive { get; set; }
}
