using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SaigonBite.Web.Models;
using SaigonBite.Web.Services;
using SaigonBite.Web.ViewModels;

namespace SaigonBite.Web.Controllers;

/// <summary>UC2 admin-only hub CRUD. Business validation remains in HubService.</summary>
[Authorize(Roles = "SystemAdmin")]
public sealed class HubsController : Controller
{
    private readonly HubService _hubs;

    public HubsController(HubService hubs) => _hubs = hubs;

    public async Task<IActionResult> Index(CancellationToken ct)
        => View(new HubIndexVm { Hubs = await _hubs.GetAllAsync(ct) });

    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var details = await _hubs.GetDetailsAsync(id, ct);
        return details is null ? NotFound() : View(new HubDetailsVm { Details = details });
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken ct)
    {
        var vm = new HubFormVm { AvailableBrands = await _hubs.GetActiveBrandsAsync(ct) };
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(HubFormVm vm, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            vm.AvailableBrands = await _hubs.GetActiveBrandsAsync(ct);
            return View(vm);
        }

        try
        {
            var id = await _hubs.CreateAsync(ToCommand(vm), ct);
            TempData["Success"] = "Hub created successfully.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (DomainException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(string.Empty,
                "The hub could not be saved because of a database error. No success was recorded. Check the database and try again (E4).");
        }

        vm.AvailableBrands = await _hubs.GetActiveBrandsAsync(ct);
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var details = await _hubs.GetDetailsAsync(id, ct);
        if (details is null) return NotFound();
        if (!details.Summary.IsActive)
        {
            TempData["Error"] = "Inactive hubs are retained for history and cannot be edited.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var vm = new HubFormVm
        {
            HubId = id,
            Name = details.Summary.Name,
            District = details.Summary.District,
            Address = details.Summary.Address,
            Capacity = details.Summary.Capacity,
            SelectedBrandIds = details.Brands.Where(b => b.IsActive).Select(b => b.BrandId).ToList(),
            AvailableBrands = await _hubs.GetActiveBrandsAsync(ct)
        };
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, HubFormVm vm, CancellationToken ct)
    {
        if (id != vm.HubId) return BadRequest();
        if (!ModelState.IsValid)
        {
            vm.AvailableBrands = await _hubs.GetActiveBrandsAsync(ct);
            return View(vm);
        }

        try
        {
            await _hubs.UpdateAsync(id, ToCommand(vm), ct);
            TempData["Success"] = "Hub details and kitchen capacity updated.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (DomainException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(string.Empty,
                "The hub could not be updated because of a database error. The existing data was retained (E4).");
        }

        vm.AvailableBrands = await _hubs.GetActiveBrandsAsync(ct);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(int id, CancellationToken ct)
    {
        try
        {
            await _hubs.DeactivateAsync(id, ct);
            TempData["Success"] = "Hub deactivated. Orders and historical references were preserved.";
        }
        catch (DomainException ex)
        {
            TempData["Error"] = ex.Message;
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = "The hub could not be deactivated because of a database error.";
        }
        return RedirectToAction(nameof(Index));
    }

    private static HubUpsertCommand ToCommand(HubFormVm vm)
        => new(vm.Name, vm.District, vm.Address, vm.Capacity, vm.SelectedBrandIds);
}
