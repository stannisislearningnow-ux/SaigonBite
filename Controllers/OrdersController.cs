using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Microsoft.EntityFrameworkCore;
using SaigonBite.Web.Data;
using SaigonBite.Web.Data.Entities;
using SaigonBite.Web.Services;
using SaigonBite.Web.ViewModels;

namespace SaigonBite.Web.Controllers;

[Authorize(Roles = "LocalCustomer,ForeignTourist")]
public sealed class OrdersController : Controller
{
    private const string BasketKey = "UC1_BASKET";
    private readonly SaigonBiteContext _db;
    private readonly OrderService _orders;
    private readonly OrderWorkflowService _workflow;
    private readonly PaymentStrategyFactory _payments;
    private readonly IWebHostEnvironment _environment;

    public OrdersController(
        SaigonBiteContext db, OrderService orders,
        OrderWorkflowService workflow, PaymentStrategyFactory payments,
        IWebHostEnvironment environment)
    {
        _db = db;
        _orders = orders;
        _workflow = workflow;
        _payments = payments;
        _environment = environment;
    }

    [HttpGet]
    public async Task<IActionResult> Checkout(CancellationToken ct)
    {
        var basket = ReadBasket();
        if (basket.Count == 0)
        {
            TempData["Error"] = "Your basket is empty.";
            return RedirectToAction("Index", "Browse");
        }

        var hubId = HttpContext.Session.GetInt32("UC1_HUB");
        if (!hubId.HasValue) return RedirectToAction("Index", "Browse");
        var hub = await _db.Set<Hub>().SingleOrDefaultAsync(h => h.HubId == hubId && h.IsActive, ct);
        if (hub is null) return RedirectToAction("Index", "Browse");

        var role = User.FindFirst("CustomerType")?.Value ?? "";
        var methods = _payments.GetAvailableMethods(role, 0m);
        var vm = new CheckoutVm
        {
            HubId = hub.HubId,
            HubName = hub.Name,
            CustomerType = role == "LocalCustomer" ? "Local customer" : "Foreign tourist",
            AvailablePaymentMethods = methods,
            PaymentMethod = methods.FirstOrDefault() ?? "",
            Lines = basket,
            AllowPaymentFailureSimulation = _environment.IsDevelopment()
        };
        try
        {
            vm.Quote = await _orders.PreviewAsync(CurrentUserId(), role, hub.HubId, vm.DistanceKm,
                null, basket.Select(x => new BasketItemCommand(x.MenuItemId, x.Quantity)).ToList(), ct);
            vm.AvailablePaymentMethods = _payments.GetAvailableMethods(role, vm.Quote.RoundedTotal);
            if (!vm.AvailablePaymentMethods.Contains(vm.PaymentMethod))
                vm.PaymentMethod = vm.AvailablePaymentMethods.FirstOrDefault() ?? "";
        }
        catch (DomainException ex)
        {
            vm.ErrorMessage = ex.Message;
        }
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Preview(CheckoutVm model, CancellationToken ct)
    {
        var basket = ReadBasket();
        var hubId = HttpContext.Session.GetInt32("UC1_HUB");
        if (!hubId.HasValue || basket.Count == 0) return RedirectToAction("Index", "Browse");

        model.Lines = basket;
        model.HubId = hubId.Value;
        model.CustomerType = User.FindFirst("CustomerType")?.Value ?? "";
        model.AllowPaymentFailureSimulation = _environment.IsDevelopment();
        model.SimulatePaymentFailure = _environment.IsDevelopment() && model.SimulatePaymentFailure;
        model.HubName = (await _db.Set<Hub>().SingleOrDefaultAsync(h => h.HubId == hubId, ct))?.Name ?? "";
        try
        {
            model.Quote = await _orders.PreviewAsync(CurrentUserId(), model.CustomerType,
                hubId.Value, model.DistanceKm, model.VoucherCode,
                basket.Select(x => new BasketItemCommand(x.MenuItemId, x.Quantity)).ToList(), ct);
            model.AvailablePaymentMethods = _payments.GetAvailableMethods(model.CustomerType, model.Quote.RoundedTotal);
            if (!model.AvailablePaymentMethods.Contains(model.PaymentMethod))
                model.PaymentMethod = model.AvailablePaymentMethods.FirstOrDefault() ?? "";
        }
        catch (DomainException ex)
        {
            model.ErrorMessage = ex.Message;
            ModelState.AddModelError("", ex.Message);
            model.AvailablePaymentMethods = _payments.GetAvailableMethods(model.CustomerType, 0m);
        }
        return View("Checkout", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Place(CheckoutVm model, CancellationToken ct)
    {
        var basket = ReadBasket();
        var hubId = HttpContext.Session.GetInt32("UC1_HUB");
        if (!hubId.HasValue || basket.Count == 0)
            return RedirectToAction("Index", "Browse");

        var role = User.FindFirst("CustomerType")?.Value ?? "";
        var customerId = CurrentUserId();
        var methods = _payments.GetAvailableMethods(role, 0m);
        if (!methods.Contains(model.PaymentMethod))
        {
            ModelState.AddModelError(nameof(model.PaymentMethod), "This payment method is not allowed for your account.");
        }

        if (!ModelState.IsValid)
        {
            model.Lines = basket;
            model.AvailablePaymentMethods = methods;
            model.CustomerType = role == "LocalCustomer" ? "Local customer" : "Foreign tourist";
            model.AllowPaymentFailureSimulation = _environment.IsDevelopment();
            model.SimulatePaymentFailure = _environment.IsDevelopment() && model.SimulatePaymentFailure;
            model.HubId = hubId.Value;
            var selectedHub = await _db.Set<Hub>().SingleOrDefaultAsync(h => h.HubId == hubId, ct);
            model.HubName = selectedHub?.Name ?? "Selected hub";
            return View("Checkout", model);
        }

        try
        {
            var result = await _orders.PlaceAsync(customerId, role, new CreateOrderCommand(
                hubId.Value,
                model.DeliveryAddress,
                model.DistanceKm,
                model.DeliveryNote,
                model.VoucherCode,
                model.PaymentMethod,
                basket.Select(x => new BasketItemCommand(x.MenuItemId, x.Quantity)).ToList(),
                _environment.IsDevelopment() && model.SimulatePaymentFailure), ct);

            WriteBasket([]);
            HttpContext.Session.Remove("UC1_HUB");
            return RedirectToAction(nameof(Details), new { id = result.OrderId });
        }
        catch (DomainException ex)
        {
            ModelState.AddModelError("", ex.Message);
            model.ErrorMessage = ex.Message;
            model.Lines = basket;
            model.AllowPaymentFailureSimulation = _environment.IsDevelopment();
            model.SimulatePaymentFailure = _environment.IsDevelopment() && model.SimulatePaymentFailure;
            model.CustomerType = role == "LocalCustomer" ? "Local customer" : "Foreign tourist";
            model.HubId = hubId.Value;
            model.HubName = (await _db.Set<Hub>().SingleOrDefaultAsync(h => h.HubId == hubId, ct))?.Name ?? "";
            model.AvailablePaymentMethods = methods;
            try
            {
                model.Quote = await _orders.PreviewAsync(customerId, role, hubId.Value,
                    model.DistanceKm, model.VoucherCode,
                    basket.Select(x => new BasketItemCommand(x.MenuItemId, x.Quantity)).ToList(), ct);
                model.AvailablePaymentMethods = _payments.GetAvailableMethods(role, model.Quote.RoundedTotal);
            }
            catch (DomainException) { }
            return View("Checkout", model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var customerId = CurrentUserId();
        var orders = await (from o in _db.Set<Order>()
                            join h in _db.Set<Hub>() on o.HubId equals h.HubId
                            where o.CustomerId == customerId
                            orderby o.PlacedAt descending
                            select new OrderListItemVm
                            {
                                OrderId = o.OrderId,
                                OrderNumber = o.OrderNumber,
                                HubName = h.Name,
                                Status = o.Status,
                                PlacedAt = o.PlacedAt,
                                RoundedTotal = o.RoundedTotal
                            }).ToListAsync(ct);
        return View(orders);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var customerId = CurrentUserId();
        var order = await _db.Set<Order>().SingleOrDefaultAsync(
            o => o.OrderId == id && o.CustomerId == customerId, ct);
        if (order is null) return NotFound();

        var hub = await _db.Set<Hub>().SingleAsync(h => h.HubId == order.HubId, ct);
        var lines = await (from line in _db.Set<OrderLine>()
                           where line.OrderId == id
                           select new BasketLineVm
                           {
                               MenuItemId = line.MenuItemId,
                               Quantity = line.Quantity,
                               Name = line.ItemNameSnapshot,
                               Category = line.CategorySnapshot,
                               UnitPrice = line.UnitPriceSnapshot,
                               Emoji = line.CategorySnapshot.Contains("Noodle") ? "🍜" : "🥖"
                           }).ToListAsync(ct);

        var history = await (from item in _db.Set<OrderStatusHistory>()
                             join actor in _db.Set<User>() on item.ChangedByUserId equals actor.UserId
                             where item.OrderId == id
                             orderby item.ChangedAt
                             select new StatusHistoryVm
                             {
                                 FromStatus = item.FromStatus,
                                 ToStatus = item.ToStatus,
                                 ChangedAt = item.ChangedAt,
                                 ActorName = actor.DisplayName,
                                 Reason = item.Reason
                             }).ToListAsync(ct);

        return View(new OrderDetailsVm
        {
            OrderId = order.OrderId,
            OrderNumber = order.OrderNumber,
            HubName = hub.Name,
            Status = order.Status,
            PlacedAt = order.PlacedAt,
            DeliveryAddress = order.DeliveryAddress,
            DistanceKm = order.DistanceKm,
            LoadSnapshot = order.LoadSnapshot,
            RainSnapshot = order.RainSnapshot,
            PaymentMethod = order.PaymentMethod,
            Subtotal = order.Subtotal,
            QuietKitchenDiscount = order.QuietKitchenDiscount,
            VoucherDiscount = order.VoucherDiscount,
            DeliveryFee = order.DeliveryFee,
            RushSurcharge = order.RushSurcharge,
            RainSurcharge = order.RainSurcharge,
            RoundedTotal = order.RoundedTotal,
            CanEditOrCancel = order.Status == "Placed",
            CanCancel = order.Status is "Placed" or "Confirmed",
            Lines = lines,
            History = history
        });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var customerId = CurrentUserId();
        var order = await _db.Set<Order>().SingleOrDefaultAsync(o =>
            o.OrderId == id && o.CustomerId == customerId && o.Status == "Placed", ct);
        if (order is null) return BadRequest("Only your own Placed order can be edited (BR17).");

        var lines = await _db.Set<OrderLine>().Where(x => x.OrderId == id).ToListAsync(ct);
        var brandIds = await _db.Set<HubBrand>().Where(x => x.HubId == order.HubId)
            .Select(x => x.BrandId).ToListAsync(ct);
        var items = await _db.Set<MenuItem>().Where(x =>
            brandIds.Contains(x.BrandId) && x.IsActive && x.IsAvailable).ToListAsync(ct);

        return View(new EditOrderVm
        {
            OrderId = id,
            OrderNumber = order.OrderNumber,
            CurrentLines = lines.Select(x => new BasketLineVm
            {
                MenuItemId = x.MenuItemId, Name = x.ItemNameSnapshot, Category = x.CategorySnapshot,
                UnitPrice = x.UnitPriceSnapshot, Quantity = x.Quantity
            }).ToList(),
            AvailableItems = items.Select(x => new MenuItemCardVm
            {
                MenuItemId = x.MenuItemId, Name = x.Name, Category = x.Category,
                Price = x.Price, Description = x.Description ?? "", BrandName = ""
            }).ToList()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, List<EditLineInputVm> lines, CancellationToken ct)
    {
        try
        {
            await _orders.EditPlacedOrderAsync(CurrentUserId(), id,
                lines.Where(x => x.Quantity > 0)
                     .Select(x => new BasketItemCommand(x.MenuItemId, x.Quantity)).ToList(), ct);
            TempData["Success"] = "Your Placed order has been updated.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (DomainException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Edit), new { id });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, CancellationToken ct)
    {
        try
        {
            await _workflow.ChangeStateAsync(id, CurrentUserId(),
                User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? "",
                "Cancelled", "Cancelled by customer.", ct: ct);
            TempData["Success"] = "Order cancelled. Any online payment is marked as fully refunded in the simulation.";
        }
        catch (DomainException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    private int CurrentUserId()
        => int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
            ?? throw new InvalidOperationException("User ID claim is missing."));

    private List<BasketLineVm> ReadBasket()
    {
        var json = HttpContext.Session.GetString(BasketKey);
        return string.IsNullOrWhiteSpace(json)
            ? []
            : System.Text.Json.JsonSerializer.Deserialize<List<BasketLineVm>>(json) ?? [];
    }

    private void WriteBasket(List<BasketLineVm> basket)
        => HttpContext.Session.SetString(BasketKey, System.Text.Json.JsonSerializer.Serialize(basket));
}

public sealed class EditLineInputVm
{
    public int MenuItemId { get; set; }
    public int Quantity { get; set; }
}
