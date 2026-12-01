using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaigonBite.Web.Models;
using SaigonBite.Web.Services;
using SaigonBite.Web.ViewModels;

namespace SaigonBite.Web.Controllers;

[Authorize(Roles = "SystemAdmin")]
public sealed class BrandsController : Controller
{
    private readonly CatalogAdminService _catalog;
    public BrandsController(CatalogAdminService catalog) => _catalog = catalog;

    public async Task<IActionResult> Index(CancellationToken ct)
        => View(new BrandIndexVm { Brands = await _catalog.GetBrandsAsync(ct) });

    [HttpGet] public IActionResult Create() => View(new BrandFormVm());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BrandFormVm model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);
        try
        {
            await _catalog.CreateBrandAsync(new BrandCommand(model.Name, model.Description), ct);
            TempData["Success"] = "Brand created.";
            return RedirectToAction(nameof(Index));
        }
        catch (DomainException ex) { ModelState.AddModelError("", ex.Message); return View(model); }
    }

    [HttpGet] public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var brand = (await _catalog.GetBrandsAsync(ct)).SingleOrDefault(x => x.BrandId == id);
        return brand is null ? NotFound() : View(new BrandFormVm { BrandId = id, Name = brand.Name, Description = brand.Description });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, BrandFormVm model, CancellationToken ct)
    {
        if (id != model.BrandId) return BadRequest();
        if (!ModelState.IsValid) return View(model);
        try
        {
            await _catalog.UpdateBrandAsync(id, new BrandCommand(model.Name, model.Description), ct);
            TempData["Success"] = "Brand updated.";
            return RedirectToAction(nameof(Index));
        }
        catch (DomainException ex) { ModelState.AddModelError("", ex.Message); return View(model); }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetActive(int id, bool active, CancellationToken ct)
    {
        try { await _catalog.SetBrandActiveAsync(id, active, ct); TempData["Success"] = active ? "Brand reactivated." : "Brand deactivated. Historical references were retained."; }
        catch (DomainException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeletePermanently(int id, CancellationToken ct)
    {
        try
        {
            await _catalog.DeleteBrandPermanentlyAsync(id, ct);
            TempData["Success"] = "Brand permanently deleted. Its unused hub assignments were removed.";
        }
        catch (DomainException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }
}
