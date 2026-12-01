using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SaigonBite.Web.Data;
using SaigonBite.Web.Data.Entities;
using SaigonBite.Web.Services;
using SaigonBite.Web.ViewModels;

namespace SaigonBite.Web.Controllers;

/// <summary>Thin role-gated endpoints. State rules live in OrderWorkflowService.</summary>
[Authorize(Roles = "KitchenStaff,Shipper,SystemAdmin")]
public sealed class OperationsController : Controller
{
    private readonly OrderWorkflowService _workflow;
    private readonly SaigonBiteContext _db;

    public OperationsController(OrderWorkflowService workflow, SaigonBiteContext db)
    {
        _workflow = workflow;
        _db = db;
    }

    public async Task<IActionResult> Queue(CancellationToken ct)
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var role = User.FindFirst(ClaimTypes.Role)!.Value;
        var query = _db.Set<Order>().AsQueryable();

        if (role == "KitchenStaff")
        {
            var staff = await _db.Set<KitchenStaffProfile>().SingleOrDefaultAsync(x => x.UserId == userId, ct);
            if (staff is null) return Forbid();
            query = query.Where(o => o.HubId == staff.HubId &&
                (o.Status == "Placed" || o.Status == "Confirmed" || o.Status == "Preparing"));
        }
        else if (role == "Shipper")
        {
            query = query.Where(o => o.AssignedShipperId == userId &&
                (o.Status == "Ready" || o.Status == "Out for Delivery"));
        }
        else
        {
            query = query.Where(o => o.Status == "Ready" || o.Status == "Confirmed");
        }

        var rows = await (from o in query
                          join h in _db.Set<Hub>() on o.HubId equals h.HubId
                          orderby o.PlacedAt
                          select new OperationsQueueItemVm
                          {
                              OrderId = o.OrderId,
                              OrderNumber = o.OrderNumber,
                              HubName = h.Name,
                              Status = o.Status,
                              DeliveryAddress = o.DeliveryAddress,
                              PaymentMethod = o.PaymentMethod,
                              RoundedTotal = o.RoundedTotal,
                              AssignedShipperId = o.AssignedShipperId
                          }).ToListAsync(ct);

        var vm = new OperationsQueueVm { Role = role, Orders = rows };
        if (role == "SystemAdmin")
            vm.Shippers = await _db.Set<User>()
                .Where(u => u.Role == "Shipper" && u.IsActive)
                .Select(u => new ShipperOptionVm { UserId = u.UserId, DisplayName = u.DisplayName })
                .ToListAsync(ct);

        return View(vm);
    }

    [HttpPost]
    [Authorize(Roles = "SystemAdmin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignShipper(int orderId, int shipperId, CancellationToken ct)
    {
        try
        {
            var adminId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            await _workflow.AssignShipperAsync(orderId, adminId, shipperId, ct);
            TempData["Success"] = "Shipper assignment saved.";
        }
        catch (DomainException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Queue));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeState(int orderId, string targetStatus, string? reason, bool cashConfirmed, CancellationToken ct)
    {
        try
        {
            var id = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var role = User.FindFirst(ClaimTypes.Role)!.Value;
            await _workflow.ChangeStateAsync(orderId, id, role, targetStatus, reason, cashConfirmed, ct);
            TempData["Success"] = "Order status updated.";
        }
        catch (DomainException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Queue));
    }
}
