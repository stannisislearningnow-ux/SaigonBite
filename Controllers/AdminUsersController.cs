using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaigonBite.Web.Models;
using SaigonBite.Web.Services;
using SaigonBite.Web.ViewModels;

namespace SaigonBite.Web.Controllers;

[Authorize(Roles = "SystemAdmin")]
public sealed class AdminUsersController : Controller
{
    private readonly AdminUserService _users;
    public AdminUsersController(AdminUserService users) => _users = users;

    public async Task<IActionResult> Index(CancellationToken ct)
        => View(new AdminUserIndexVm { Users = await _users.GetAllAsync(ct) });

    [HttpGet] public async Task<IActionResult> Create(CancellationToken ct)
        => View(await LoadHubsAsync(new AdminUserFormVm(), ct));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AdminUserFormVm model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(await LoadHubsAsync(model, ct));
        try
        {
            await _users.CreateAsync(ToCommand(model), ct);
            TempData["Success"] = "User account created.";
            return RedirectToAction(nameof(Index));
        }
        catch (DomainException ex) { ModelState.AddModelError("", ex.Message); return View(await LoadHubsAsync(model, ct)); }
    }

    [HttpGet] public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var user = await _users.GetAsync(id, ct);
        if (user is null) return NotFound();
        var model = new AdminUserFormVm { UserId = user.UserId, Role = user.Role, DisplayName = user.DisplayName,
            Email = user.Email, PhoneNumber = user.PhoneNumber, PassportNumber = user.PassportNumber,
            Nationality = user.Nationality, IsActive = user.IsActive };
        return View(await LoadHubsAsync(model, ct));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AdminUserFormVm model, CancellationToken ct)
    {
        if (id != model.UserId) return BadRequest();
        if (!ModelState.IsValid) return View(await LoadHubsAsync(model, ct));
        try
        {
            await _users.UpdateAsync(id, ToCommand(model), ct);
            TempData["Success"] = "User account updated.";
            return RedirectToAction(nameof(Index));
        }
        catch (DomainException ex) { ModelState.AddModelError("", ex.Message); return View(await LoadHubsAsync(model, ct)); }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetActive(int id, bool active, CancellationToken ct)
    {
        var adminId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        try { await _users.SetActiveAsync(id, adminId, active, ct); TempData["Success"] = active ? "Account reactivated." : "Account deactivated; its historical references remain."; }
        catch (DomainException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }

    private async Task<AdminUserFormVm> LoadHubsAsync(AdminUserFormVm model, CancellationToken ct)
    {
        model.ActiveHubs = await _users.GetActiveHubsAsync(ct);
        return model;
    }
    private static AdminUserCommand ToCommand(AdminUserFormVm m)
        => new(m.Role, m.DisplayName, m.Email, m.PhoneNumber, m.PassportNumber, m.Nationality,
            m.HubId, m.NewPassword, m.IsActive);
}
