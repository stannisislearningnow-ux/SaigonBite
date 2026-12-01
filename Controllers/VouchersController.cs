using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaigonBite.Web.Models;
using SaigonBite.Web.Services;
using SaigonBite.Web.ViewModels;

namespace SaigonBite.Web.Controllers;

[Authorize(Roles = "SystemAdmin")]
public sealed class VouchersController : Controller
{
    private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);
    private readonly VoucherAdminService _vouchers;
    public VouchersController(VoucherAdminService vouchers) => _vouchers = vouchers;

    public async Task<IActionResult> Index(CancellationToken ct)
        => View(new VoucherIndexVm { Vouchers = await _vouchers.GetAllAsync(ct) });

    [HttpGet] public IActionResult Create() => View(new VoucherFormVm());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VoucherFormVm model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);
        try
        {
            await _vouchers.CreateAsync(ToCommand(model), ct);
            TempData["Success"] = "Voucher created.";
            return RedirectToAction(nameof(Index));
        }
        catch (DomainException ex) { ModelState.AddModelError("", ex.Message); return View(model); }
    }

    [HttpGet] public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var v = (await _vouchers.GetAllAsync(ct)).SingleOrDefault(x => x.VoucherId == id);
        if (v is null) return NotFound();
        return View(new VoucherFormVm { VoucherId = id, Code = v.Code, Type = v.Type, Value = v.Value,
            MaxDiscount = v.MaxDiscount, MinSubtotal = v.MinSubtotal,
            ValidFromLocal = v.ValidFrom.ToOffset(VietnamOffset).DateTime,
            ValidToLocal = v.ValidTo.ToOffset(VietnamOffset).DateTime });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VoucherFormVm model, CancellationToken ct)
    {
        if (id != model.VoucherId) return BadRequest();
        if (!ModelState.IsValid) return View(model);
        try
        {
            await _vouchers.UpdateAsync(id, ToCommand(model), ct);
            TempData["Success"] = "Voucher updated.";
            return RedirectToAction(nameof(Index));
        }
        catch (DomainException ex) { ModelState.AddModelError("", ex.Message); return View(model); }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetActive(int id, bool active, CancellationToken ct)
    {
        try { await _vouchers.SetActiveAsync(id, active, ct); TempData["Success"] = active ? "Voucher reactivated." : "Voucher deactivated."; }
        catch (DomainException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }

    private static VoucherCommand ToCommand(VoucherFormVm m)
    {
        var from = DateTime.SpecifyKind(m.ValidFromLocal, DateTimeKind.Unspecified);
        var to = DateTime.SpecifyKind(m.ValidToLocal, DateTimeKind.Unspecified);
        return new VoucherCommand(m.Code, m.Type, m.Value, m.MaxDiscount, m.MinSubtotal,
            new DateTimeOffset(from, VietnamOffset), new DateTimeOffset(to, VietnamOffset));
    }
}
