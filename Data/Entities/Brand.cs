namespace SaigonBite.Web.Data.Entities;

public sealed class Brand
{
    public int BrandId { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public bool IsActive { get; set; }
}
