using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SaigonBite.Web.Data;
using SaigonBite.Web.Data.Entities;
using SaigonBite.Web.Services;
using SaigonBite.Web.ViewModels;

namespace SaigonBite.Web.Controllers;

[Authorize(Roles = "LocalCustomer,ForeignTourist")]
public sealed class BrowseController : Controller
{
    private const string BasketKey = "UC1_BASKET";
    private readonly SaigonBiteContext _db;
    private readonly OrderService _orders;

    public BrowseController(SaigonBiteContext db, OrderService orders)
    {
        _db = db;
        _orders = orders;
    }

    public async Task<IActionResult> Index(int? hubId, string? search, string? category, CancellationToken ct)
    {
        var hubs = await _db.Set<Hub>().Where(h => h.IsActive).OrderBy(h => h.Name).ToListAsync(ct);
        var result = new List<HubCardVm>();
        foreach (var hub in hubs)
        {
            var active = await _db.Set<Order>().CountAsync(o =>
                o.HubId == hub.HubId && (o.Status == "Confirmed" || o.Status == "Preparing"), ct);
            var load = hub.Capacity <= 0 ? 1m : (decimal)active / hub.Capacity;
            result.Add(new HubCardVm
            {
                HubId = hub.HubId,
                Name = hub.Name,
                District = hub.District,
                LoadPercent = load * 100m,
                DistanceKmDisplay = hub.HubId == hubId ? 2 : 3,
                QuietKitchen = load < 0.30m,
                AcceptingOrders = load < 0.90m
            });
        }

        var selected = hubId ?? HttpContext.Session.GetInt32("UC1_HUB") ?? hubs.FirstOrDefault()?.HubId;
        var menu = new List<MenuItemCardVm>();
        if (selected.HasValue)
        {
            var brandIds = await _db.Set<HubBrand>().Where(x => x.HubId == selected.Value)
                .Select(x => x.BrandId).ToListAsync(ct);
            var query = from item in _db.Set<MenuItem>()
                        join brand in _db.Set<Brand>() on item.BrandId equals brand.BrandId
                        where brandIds.Contains(item.BrandId) && item.IsActive && item.IsAvailable && brand.IsActive
                        select new MenuItemCardVm
                        {
                            MenuItemId = item.MenuItemId,
                            Name = item.Name,
                            Category = item.Category,
                            BrandName = brand.Name,
                            Description = item.Description ?? "",
                            Price = item.Price,
                            Emoji = item.Category.Contains("Noodle") ? "🍜"
                                : item.Category.Contains("Banh") ? "🥖"
                                : item.Category.Contains("Rice") ? "🍚" : "🥗"
                        };
            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(x => x.Name.Contains(search) || x.BrandName.Contains(search));
            if (!string.IsNullOrWhiteSpace(category) && category != "All dishes")
                query = query.Where(x => x.Category == category);
            menu = await query.OrderBy(x => x.BrandName).ThenBy(x => x.Name).ToListAsync(ct);
        }

        var basketLines = ReadBasket();
        return View(new BrowseVm
        {
            SelectedHubId = selected,
            Search = search,
            Category = category,
            Hubs = result,
            MenuItems = menu,
            BasketLines = basketLines,
            BasketCount = basketLines.Sum(x => x.Quantity)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int hubId, int menuItemId, int quantity = 1, CancellationToken ct = default)
    {
        if (quantity is < 1 or > 20)
        {
            TempData["Error"] = "Quantity must be between 1 and 20.";
            return RedirectToAction(nameof(Index), new { hubId });
        }

        var item = (await _orders.LoadEligibleItemsAsync(hubId, [menuItemId], ct)).SingleOrDefault();
        if (item is null)
        {
            TempData["Error"] = "This item is unavailable at the selected hub.";
            return RedirectToAction(nameof(Index), new { hubId });
        }

        var basket = ReadBasket();
        var oldHub = HttpContext.Session.GetInt32("UC1_HUB");
        if (oldHub.HasValue && oldHub.Value != hubId) basket.Clear(); // one hub per order
        HttpContext.Session.SetInt32("UC1_HUB", hubId);

        var current = basket.SingleOrDefault(x => x.MenuItemId == menuItemId);
        if (current is null)
        {
            if (basket.Count >= 30)
            {
                TempData["Error"] = "An order can contain up to 30 different item lines (BR12).";
                return RedirectToAction(nameof(Index), new { hubId });
            }

            var brand = await _db.Set<Brand>().SingleAsync(b => b.BrandId == item.BrandId, ct);
            basket.Add(new BasketLineVm
            {
                MenuItemId = item.MenuItemId,
                Quantity = quantity,
                Name = item.Name,
                Category = item.Category,
                BrandName = brand.Name,
                UnitPrice = item.Price,
                Emoji = item.Category.Contains("Noodle") ? "🍜" : item.Category.Contains("Banh") ? "🥖" : "🍚"
            });
        }
        else
        {
            if (current.Quantity + quantity > 20)
            {
                TempData["Error"] = "A line cannot exceed quantity 20.";
                return RedirectToAction(nameof(Index), new { hubId });
            }
            current.Quantity += quantity;
        }

        WriteBasket(basket);
        return RedirectToAction(nameof(Index), new { hubId });
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateQuantity(int menuItemId, int quantity, CancellationToken ct)
    {
        var basket = ReadBasket();
        var line = basket.SingleOrDefault(x => x.MenuItemId == menuItemId);
        var hubId = HttpContext.Session.GetInt32("UC1_HUB");
        if (line is null || !hubId.HasValue)
        {
            TempData["Error"] = "That item is no longer in your basket.";
            return RedirectToAction(nameof(Index));
        }

        if (quantity is < 1 or > 20)
        {
            TempData["Error"] = "Each order line must have a quantity from 1 to 20 (BR12).";
            return RedirectToAction(nameof(Index), new { hubId });
        }

        var eligible = await _orders.LoadEligibleItemsAsync(hubId.Value, [menuItemId], ct);
        var item = eligible.SingleOrDefault();
        if (item is null)
        {
            basket.Remove(line);
            WriteBasket(basket);
            if (basket.Count == 0) HttpContext.Session.Remove("UC1_HUB");
            TempData["Error"] = "This menu item is no longer available and was removed from your basket.";
            return RedirectToAction(nameof(Index), new { hubId });
        }

        var brand = await _db.Set<Brand>().SingleAsync(x => x.BrandId == item.BrandId, ct);
        line.Quantity = quantity;
        line.Name = item.Name;
        line.Category = item.Category;
        line.BrandName = brand.Name;
        line.UnitPrice = item.Price;
        WriteBasket(basket);
        TempData["Success"] = "Basket quantity updated.";
        return RedirectToAction(nameof(Index), new { hubId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Remove(int menuItemId)
    {
        var selectedHubId = HttpContext.Session.GetInt32("UC1_HUB");
        var basket = ReadBasket();
        var line = basket.SingleOrDefault(x => x.MenuItemId == menuItemId);
        if (line is not null) basket.Remove(line);
        WriteBasket(basket);
        if (basket.Count == 0) HttpContext.Session.Remove("UC1_HUB");
        TempData["Success"] = line is null ? "The item was already removed." : "Item removed from your basket.";
        return RedirectToAction(nameof(Index), new { hubId = selectedHubId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Clear()
    {
        var selectedHubId = HttpContext.Session.GetInt32("UC1_HUB");
        WriteBasket([]);
        HttpContext.Session.Remove("UC1_HUB");
        return RedirectToAction(nameof(Index), new { hubId = selectedHubId });
    }

    private List<BasketLineVm> ReadBasket()
    {
        var json = HttpContext.Session.GetString(BasketKey);
        return string.IsNullOrWhiteSpace(json)
            ? []
            : JsonSerializer.Deserialize<List<BasketLineVm>>(json) ?? [];
    }

    private void WriteBasket(List<BasketLineVm> basket)
        => HttpContext.Session.SetString(BasketKey, JsonSerializer.Serialize(basket));
}
