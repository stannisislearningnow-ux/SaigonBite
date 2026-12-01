using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaigonBite.Web.Services;
using SaigonBite.Web.ViewModels;

namespace SaigonBite.Web.Controllers;

[Authorize(Roles = "SystemAdmin")]
public sealed class SettingsController : Controller
{
    private readonly SystemSettingsService _settings;
    public SettingsController(SystemSettingsService settings) => _settings = settings;

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var current = await _settings.GetHeavyRainAsync(ct);
        return View(new HeavyRainVm { Enabled = current.Enabled, UpdatedAt = current.UpdatedAt });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateHeavyRain(HeavyRainVm model, CancellationToken ct)
    {
        await _settings.SetHeavyRainAsync(model.Enabled, ct);
        TempData["Success"] = model.Enabled
            ? "Heavy-rain mode enabled. New orders will include the 10,000 VND surcharge."
            : "Heavy-rain mode disabled. Existing order snapshots are unchanged.";
        return RedirectToAction(nameof(Index));
    }
}
