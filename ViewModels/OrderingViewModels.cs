using System.ComponentModel.DataAnnotations;
using SaigonBite.Web.Models;

namespace SaigonBite.Web.ViewModels;

public sealed class HubCardVm
{
    public int HubId { get; set; }
    public string Name { get; set; } = "";
    public string District { get; set; } = "";
    public decimal LoadPercent { get; set; }
    public int DistanceKmDisplay { get; set; }
    public bool QuietKitchen { get; set; }
    public bool AcceptingOrders { get; set; }
}

public sealed class MenuItemCardVm
{
    public int MenuItemId { get; set; }
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public string BrandName { get; set; } = "";
    public string Description { get; set; } = "";
    public decimal Price { get; set; }
    public string Emoji { get; set; } = "🍜";
}

public sealed class BrowseVm
{
    public int? SelectedHubId { get; set; }
    public string? Search { get; set; }
    public string? Category { get; set; }
    public List<HubCardVm> Hubs { get; set; } = [];
    public List<MenuItemCardVm> MenuItems { get; set; } = [];
    public List<BasketLineVm> BasketLines { get; set; } = [];
    public decimal BasketSubtotal => BasketLines.Sum(x => x.LineTotal);
    public int BasketCount { get; set; }
}

public sealed class BasketLineVm
{
    public int MenuItemId { get; set; }
    public int Quantity { get; set; }
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public string BrandName { get; set; } = "";
    public decimal UnitPrice { get; set; }
    public string Emoji { get; set; } = "🍜";
    public decimal LineTotal => UnitPrice * Quantity;
}

public sealed class CheckoutVm
{
    public int HubId { get; set; }
    public string HubName { get; set; } = "";
    [Required, StringLength(500)]
    public string DeliveryAddress { get; set; } = "";
    [Range(0.0, 8.0)]
    public decimal DistanceKm { get; set; } = 2.0m;
    [StringLength(500)]
    public string? DeliveryNote { get; set; }
    [StringLength(40)]
    public string? VoucherCode { get; set; }
    [Required]
    public string PaymentMethod { get; set; } = "";
    public string CustomerType { get; set; } = "";
    public IReadOnlyList<string> AvailablePaymentMethods { get; set; } = Array.Empty<string>();
    public List<BasketLineVm> Lines { get; set; } = [];
    public PriceBreakdown? Quote { get; set; }
    public string? ErrorMessage { get; set; }
    // Only displayed and accepted in Development, so payment failures can be demonstrated safely.
    public bool AllowPaymentFailureSimulation { get; set; }
    public bool SimulatePaymentFailure { get; set; }
}

public sealed class OrderListItemVm
{
    public int OrderId { get; set; }
    public string OrderNumber { get; set; } = "";
    public string HubName { get; set; } = "";
    public string Status { get; set; } = "";
    public DateTimeOffset PlacedAt { get; set; }
    public decimal RoundedTotal { get; set; }
}

public sealed class OrderDetailsVm
{
    public int OrderId { get; set; }
    public string OrderNumber { get; set; } = "";
    public string HubName { get; set; } = "";
    public string Status { get; set; } = "";
    public DateTimeOffset PlacedAt { get; set; }
    public string DeliveryAddress { get; set; } = "";
    public decimal DistanceKm { get; set; }
    public decimal LoadSnapshot { get; set; }
    public bool RainSnapshot { get; set; }
    public string PaymentMethod { get; set; } = "";
    public decimal Subtotal { get; set; }
    public decimal QuietKitchenDiscount { get; set; }
    public decimal VoucherDiscount { get; set; }
    public decimal DeliveryFee { get; set; }
    public decimal RushSurcharge { get; set; }
    public decimal RainSurcharge { get; set; }
    public decimal RoundedTotal { get; set; }
    public bool CanEditOrCancel { get; set; }
    public bool CanCancel { get; set; }
    public List<BasketLineVm> Lines { get; set; } = [];
    public List<StatusHistoryVm> History { get; set; } = [];
}

public sealed class StatusHistoryVm
{
    public string? FromStatus { get; set; }
    public string ToStatus { get; set; } = "";
    public DateTimeOffset ChangedAt { get; set; }
    public string ActorName { get; set; } = "";
    public string? Reason { get; set; }
}

public sealed class EditOrderVm
{
    public int OrderId { get; set; }
    public string OrderNumber { get; set; } = "";
    public List<MenuItemCardVm> AvailableItems { get; set; } = [];
    public List<BasketLineVm> CurrentLines { get; set; } = [];
}

public sealed class LoginVm
{
    [Required, StringLength(255)]
    public string Email { get; set; } = "";
    [Required, DataType(DataType.Password)]
    public string Password { get; set; } = "";
    public string? ReturnUrl { get; set; }
}

public sealed class RevenueReportVm
{
    public DateOnly From { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddDays(-7));
    public DateOnly To { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public decimal TotalRevenue { get; set; }
    public List<RevenueCategoryVm> ByCategory { get; set; } = [];
    public List<RevenuePaymentVm> ByPaymentMethod { get; set; } = [];
}

public sealed class RevenueCategoryVm
{
    public string Category { get; set; } = "";
    public decimal Revenue { get; set; }
}
public sealed class RevenuePaymentVm
{
    public string Method { get; set; } = "";
    public decimal Revenue { get; set; }
}


public sealed class OperationsQueueVm
{
    public string Role { get; set; } = "";
    public List<OperationsQueueItemVm> Orders { get; set; } = [];
    public List<ShipperOptionVm> Shippers { get; set; } = [];
}

public sealed class OperationsQueueItemVm
{
    public int OrderId { get; set; }
    public string OrderNumber { get; set; } = "";
    public string HubName { get; set; } = "";
    public string Status { get; set; } = "";
    public string DeliveryAddress { get; set; } = "";
    public string PaymentMethod { get; set; } = "";
    public decimal RoundedTotal { get; set; }
    public int? AssignedShipperId { get; set; }
}

public sealed class ShipperOptionVm
{
    public int UserId { get; set; }
    public string DisplayName { get; set; } = "";
}


public sealed class RegisterVm
{
    [System.ComponentModel.DataAnnotations.Required]
    public string AccountType { get; set; } = "LocalCustomer";

    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.StringLength(100)]
    public string DisplayName { get; set; } = "";

    [System.ComponentModel.DataAnnotations.EmailAddress, System.ComponentModel.DataAnnotations.StringLength(255)]
    public string? Email { get; set; }

    public string? PhoneNumber { get; set; }
    public string? PassportNumber { get; set; }
    public string? Nationality { get; set; }

    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.MinLength(8)]
    [System.ComponentModel.DataAnnotations.DataType(System.ComponentModel.DataAnnotations.DataType.Password)]
    public string Password { get; set; } = "";

    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.Compare(nameof(Password))]
    [System.ComponentModel.DataAnnotations.DataType(System.ComponentModel.DataAnnotations.DataType.Password)]
    public string ConfirmPassword { get; set; } = "";
}

public sealed class VerifyRegistrationVm
{
    [System.ComponentModel.DataAnnotations.Required]
    public string VerificationCode { get; set; } = "";
    public string DemoCode { get; set; } = "";
}

public sealed record RegistrationDraft(
    string Role, string DisplayName, string? Email, string? PhoneNumber,
    string? PassportNumber, string? Nationality, string PasswordHash);
