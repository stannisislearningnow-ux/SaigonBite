using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaigonBite.Web.Models;
using SaigonBite.Web.Services;
using SaigonBite.Web.ViewModels;

namespace SaigonBite.Web.Controllers;

[Authorize(Roles = "SystemAdmin")]
public sealed class MenuItemsController : Controller
{
    private readonly CatalogAdminService _catalog;
    public MenuItemsController(CatalogAdminService catalog) => _catalog = catalog;

    public async Task<IActionResult> Index(CancellationToken ct)
        => View(new MenuItemIndexVm { Items = await _catalog.GetMenuItemsAsync(ct) });

    [HttpGet] public async Task<IActionResult> Create(CancellationToken ct)
        => View(await LoadBrandsAsync(new MenuItemFormVm(), ct));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MenuItemFormVm model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(await LoadBrandsAsync(model, ct));
        try
        {
            await _catalog.CreateMenuItemAsync(ToCommand(model), ct);
            TempData["Success"] = "Menu item created.";
            return RedirectToAction(nameof(Index));
        }
        catch (DomainException ex) { ModelState.AddModelError("", ex.Message); return View(await LoadBrandsAsync(model, ct)); }
    }

    [HttpGet] public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var item = (await _catalog.GetMenuItemsAsync(ct)).SingleOrDefault(x => x.MenuItemId == id);
        if (item is null) return NotFound();
        var vm = new MenuItemFormVm { MenuItemId = id, BrandId = item.BrandId, Name = item.Name,
            Category = item.Category, Description = item.Description, Price = item.Price, IsAvailable = item.IsAvailable };
        return View(await LoadBrandsAsync(vm, ct));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, MenuItemFormVm model, CancellationToken ct)
    {
        if (id != model.MenuItemId) return BadRequest();
        if (!ModelState.IsValid) return View(await LoadBrandsAsync(model, ct));
        try
        {
            await _catalog.UpdateMenuItemAsync(id, ToCommand(model), ct);
            TempData["Success"] = "Menu item updated.";
            return RedirectToAction(nameof(Index));
        }
        catch (DomainException ex) { ModelState.AddModelError("", ex.Message); return View(await LoadBrandsAsync(model, ct)); }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetActive(int id, bool active, CancellationToken ct)
    {
        try { await _catalog.SetMenuItemActiveAsync(id, active, ct); TempData["Success"] = active ? "Menu item reactivated." : "Menu item deactivated."; }
        catch (DomainException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetAvailability(int id, bool available, CancellationToken ct)
    {
        try { await _catalog.SetMenuItemAvailabilityAsync(id, available, ct); TempData["Success"] = "Menu availability updated."; }
        catch (DomainException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }

    private async Task<MenuItemFormVm> LoadBrandsAsync(MenuItemFormVm model, CancellationToken ct)
    {
        model.ActiveBrands = await _catalog.GetActiveBrandOptionsAsync(ct);
        return model;
    }
    private static MenuItemCommand ToCommand(MenuItemFormVm model)
        => new(model.BrandId, model.Name, model.Category, model.Description, model.Price, model.IsAvailable);

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeletePermanently(int id, CancellationToken ct)
    {
        try
        {
            await _catalog.DeleteMenuItemPermanentlyAsync(id, ct);
            TempData["Success"] = "Menu item permanently deleted.";
        }
        catch (DomainException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }
}
