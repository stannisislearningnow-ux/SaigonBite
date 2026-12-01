namespace SaigonBite.Web.Models;

public sealed record HubBrandOption(int BrandId, string Name);
public sealed record HubBrandInfo(int BrandId, string Name, bool IsActive);

public sealed record HubSummary(
    int HubId, string Name, string District, string Address, int Capacity,
    int ActiveOrderCount, decimal CurrentLoadPercent, bool IsActive,
    bool AcceptingOrders, string StatusLabel);

public sealed record HubDetails(HubSummary Summary, IReadOnlyList<HubBrandInfo> Brands);

public sealed record HubUpsertCommand(
    string Name, string District, string Address, int Capacity,
    IReadOnlyCollection<int> BrandIds);

public sealed record HubUtilizationRow(
    int HubId, string HubName, string District, int Capacity,
    int OrdersHandled, decimal? AveragePreparationMinutes,
    int CurrentActiveOrders, decimal CurrentLoadPercent,
    int QuietKitchenDiscountCount, bool IsActive);

public sealed record HubUtilizationReport(
    DateOnly From, DateOnly To, int TotalOrdersHandled,
    decimal? AveragePreparationMinutes, int TotalQuietKitchenDiscounts,
    IReadOnlyList<HubUtilizationRow> Hubs);
