using System.ComponentModel.DataAnnotations;
using SaigonBite.Web.Models;

namespace SaigonBite.Web.ViewModels;

public sealed class HubIndexVm
{
    public IReadOnlyList<HubSummary> Hubs { get; set; } = Array.Empty<HubSummary>();
    public int ActiveHubCount => Hubs.Count(h => h.IsActive);
    public int CapacityBlockedCount => Hubs.Count(h => h.IsActive && !h.AcceptingOrders);
    public int ActiveOrderCount => Hubs.Where(h => h.IsActive).Sum(h => h.ActiveOrderCount);
    public decimal AverageLoadPercent => Hubs.Count(h => h.IsActive) == 0 ? 0m
        : Hubs.Where(h => h.IsActive).Average(h => h.CurrentLoadPercent);
}

public sealed class HubFormVm
{
    public int HubId { get; set; }
    [Required, StringLength(100)]
    [Display(Name = "Hub name")]
    public string Name { get; set; } = "";
    [Required, StringLength(80)]
    public string District { get; set; } = "";
    [Required, StringLength(255)]
    public string Address { get; set; } = "";
    [Range(1, int.MaxValue, ErrorMessage = "Capacity must be a positive whole number.")]
    [Display(Name = "Kitchen capacity")]
    public int Capacity { get; set; } = 20;
    public List<int> SelectedBrandIds { get; set; } = [];
    public IReadOnlyList<HubBrandOption> AvailableBrands { get; set; } = Array.Empty<HubBrandOption>();
}

public sealed class HubDetailsVm
{
    public HubDetails Details { get; set; } = null!;
    public IReadOnlyList<string> ActiveBrandNames => Details.Brands.Where(b => b.IsActive).Select(b => b.Name).ToList();
    public IReadOnlyList<string> InactiveBrandNames => Details.Brands.Where(b => !b.IsActive).Select(b => b.Name).ToList();
}

public sealed class HubUtilizationVm
{
    public HubUtilizationReport Report { get; set; } = null!;
}
