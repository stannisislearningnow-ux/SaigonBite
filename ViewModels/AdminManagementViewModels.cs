using System.ComponentModel.DataAnnotations;
using SaigonBite.Web.Models;

namespace SaigonBite.Web.ViewModels;

public sealed class BrandIndexVm { public IReadOnlyList<BrandAdminRow> Brands { get; set; } = Array.Empty<BrandAdminRow>(); }
public sealed class BrandFormVm
{
    public int BrandId { get; set; }
    [Required, StringLength(100)] public string Name { get; set; } = "";
    [StringLength(500)] public string? Description { get; set; }
}

public sealed class MenuItemIndexVm { public IReadOnlyList<MenuItemAdminRow> Items { get; set; } = Array.Empty<MenuItemAdminRow>(); }
public sealed class MenuItemFormVm
{
    public int MenuItemId { get; set; }
    [Range(1, int.MaxValue)] [Display(Name = "Brand")] public int BrandId { get; set; }
    [Required, StringLength(120)] public string Name { get; set; } = "";
    [Required, StringLength(80)] public string Category { get; set; } = "";
    [StringLength(500)] public string? Description { get; set; }
    [Range(typeof(decimal), "0", "9999999999")] public decimal Price { get; set; }
    [Display(Name = "Available for customer orders")] public bool IsAvailable { get; set; } = true;
    public IReadOnlyList<IdNameOption> ActiveBrands { get; set; } = Array.Empty<IdNameOption>();
}

public sealed class VoucherIndexVm { public IReadOnlyList<VoucherAdminRow> Vouchers { get; set; } = Array.Empty<VoucherAdminRow>(); }
public sealed class VoucherFormVm
{
    public int VoucherId { get; set; }
    [Required, StringLength(40)] public string Code { get; set; } = "";
    [Required] public string Type { get; set; } = "PERCENT";
    [Range(typeof(decimal), "0", "9999999999")] public decimal Value { get; set; }
    [Range(typeof(decimal), "0", "9999999999")] [Display(Name = "Maximum discount (VND)")] public decimal MaxDiscount { get; set; }
    [Range(typeof(decimal), "0", "9999999999")] [Display(Name = "Minimum subtotal (VND)")] public decimal MinSubtotal { get; set; }
    [Required, Display(Name = "Valid from (Vietnam time)")] public DateTime ValidFromLocal { get; set; } = DateTime.Today;
    [Required, Display(Name = "Valid to (Vietnam time)")] public DateTime ValidToLocal { get; set; } = DateTime.Today.AddDays(30);
}

public sealed class HeavyRainVm
{
    public bool Enabled { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}

public sealed class AdminUserIndexVm { public IReadOnlyList<AdminUserRow> Users { get; set; } = Array.Empty<AdminUserRow>(); }
public sealed class AdminUserFormVm
{
    public int UserId { get; set; }
    [Required] public string Role { get; set; } = "KitchenStaff";
    [Required, StringLength(100)] [Display(Name = "Display name")] public string DisplayName { get; set; } = "";
    [EmailAddress, StringLength(255)] public string? Email { get; set; }
    [Phone, StringLength(10)] [Display(Name = "Vietnamese phone number")] public string? PhoneNumber { get; set; }
    [StringLength(9)] [Display(Name = "Passport number")] public string? PassportNumber { get; set; }
    [StringLength(80)] public string? Nationality { get; set; }
    [Display(Name = "Kitchen hub")] public int? HubId { get; set; }
    [DataType(DataType.Password), MinLength(8)] [Display(Name = "Password")] public string? NewPassword { get; set; }
    [Display(Name = "Account active")] public bool IsActive { get; set; } = true;
    public IReadOnlyList<IdNameOption> ActiveHubs { get; set; } = Array.Empty<IdNameOption>();
    public bool IsCreate => UserId == 0;
}
