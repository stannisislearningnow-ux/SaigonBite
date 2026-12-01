namespace SaigonBite.Web.Models;

public sealed record IdNameOption(int Id, string Name);

public sealed record BrandAdminRow(int BrandId, string Name, string? Description, bool IsActive, int MenuItemCount, int HubCount);
public sealed record BrandCommand(string Name, string? Description);

public sealed record MenuItemAdminRow(int MenuItemId, int BrandId, string BrandName, string Name, string Category, string? Description, decimal Price, bool IsAvailable, bool IsActive, int OrderLineCount);
public sealed record MenuItemCommand(int BrandId, string Name, string Category, string? Description, decimal Price, bool IsAvailable);

public sealed record VoucherAdminRow(int VoucherId, string Code, string Type, decimal Value, decimal MaxDiscount, decimal MinSubtotal, DateTimeOffset ValidFrom, DateTimeOffset ValidTo, bool IsActive, int UsageCount);
public sealed record VoucherCommand(string Code, string Type, decimal Value, decimal MaxDiscount, decimal MinSubtotal, DateTimeOffset ValidFrom, DateTimeOffset ValidTo);

public sealed record HeavyRainSetting(bool Enabled, DateTimeOffset? UpdatedAt);

public sealed record AdminUserRow(int UserId, string Role, string DisplayName, string? Email, string? PhoneNumber, string? PassportNumber, string? Nationality, string? HubName, bool IsActive, DateTimeOffset CreatedAt);

public sealed record AdminUserCommand(
    string Role,
    string DisplayName,
    string? Email,
    string? PhoneNumber,
    string? PassportNumber,
    string? Nationality,
    int? HubId,
    string? NewPassword,
    bool IsActive = true);
