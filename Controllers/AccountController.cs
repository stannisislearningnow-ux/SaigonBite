using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SaigonBite.Web.Data;
using SaigonBite.Web.Data.Entities;
using SaigonBite.Web.Services;
using SaigonBite.Web.ViewModels;

namespace SaigonBite.Web.Controllers;

public sealed class AccountController : Controller
{
    private readonly SaigonBiteContext _db;
    private readonly PasswordHasher<User> _hasher = new();

    public AccountController(SaigonBiteContext db) => _db = db;

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
        => View(new LoginVm { ReturnUrl = returnUrl });

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginVm model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);

        var loginId = model.Email.Trim();
        var user = await _db.Set<User>().SingleOrDefaultAsync(
            u => u.Email == loginId && u.IsActive, ct);
        if (user is null)
        {
            var localProfile = await _db.Set<LocalCustomerProfile>()
                .SingleOrDefaultAsync(p => p.PhoneNumber == loginId, ct);
            if (localProfile is not null)
                user = await _db.Set<User>().SingleOrDefaultAsync(u =>
                    u.UserId == localProfile.UserId && u.IsActive, ct);
        }

        if (user is null || _hasher.VerifyHashedPassword(user, user.PasswordHash, model.Password)
            == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError("", "Email or password is incorrect.");
            return View(model);
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new(ClaimTypes.Name, user.DisplayName),
            new(ClaimTypes.Role, user.Role),
            new("CustomerType", user.Role)
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            return Redirect(model.ReturnUrl);
        return RedirectToAction("Index", "Browse");
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Register() => View(new RegisterVm());

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterVm model, CancellationToken ct)
    {
        if (model.AccountType is not ("LocalCustomer" or "ForeignTourist"))
            ModelState.AddModelError(nameof(model.AccountType), "Choose Local Customer or Foreign Tourist.");

        if (model.AccountType == "LocalCustomer")
        {
            if (string.IsNullOrWhiteSpace(model.PhoneNumber) ||
                !System.Text.RegularExpressions.Regex.IsMatch(model.PhoneNumber, @"^(03|05|07|08|09)\d{8}$"))
                ModelState.AddModelError(nameof(model.PhoneNumber), "Use a 10-digit Vietnamese mobile number starting 03, 05, 07, 08 or 09.");
        }
        else if (model.AccountType == "ForeignTourist")
        {
            if (string.IsNullOrWhiteSpace(model.Email) ||
                !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(model.Email))
                ModelState.AddModelError(nameof(model.Email), "A valid email is required for a tourist account.");
            if (string.IsNullOrWhiteSpace(model.PassportNumber) ||
                !System.Text.RegularExpressions.Regex.IsMatch(model.PassportNumber, @"^[A-Za-z0-9]{6,9}$"))
                ModelState.AddModelError(nameof(model.PassportNumber), "Passport number must be 6-9 alphanumeric characters.");
            if (string.IsNullOrWhiteSpace(model.Nationality))
                ModelState.AddModelError(nameof(model.Nationality), "Nationality is required.");
        }

        if (!string.IsNullOrWhiteSpace(model.Email) &&
            await _db.Set<User>().AnyAsync(u => u.Email == model.Email.Trim(), ct))
            ModelState.AddModelError(nameof(model.Email), "This email is already registered.");

        if (model.AccountType == "LocalCustomer" && !string.IsNullOrWhiteSpace(model.PhoneNumber) &&
            await _db.Set<LocalCustomerProfile>().AnyAsync(p => p.PhoneNumber == model.PhoneNumber, ct))
            ModelState.AddModelError(nameof(model.PhoneNumber), "This phone number is already registered.");

        if (model.AccountType == "ForeignTourist" && !string.IsNullOrWhiteSpace(model.PassportNumber) &&
            await _db.Set<TouristProfile>().AnyAsync(p => p.PassportNumber == model.PassportNumber, ct))
            ModelState.AddModelError(nameof(model.PassportNumber), "This passport number is already registered.");

        if (!ModelState.IsValid) return View(model);

        var role = model.AccountType;
        var draftUser = new User
        {
            Role = role, DisplayName = model.DisplayName.Trim(),
            Email = string.IsNullOrWhiteSpace(model.Email) ? null : model.Email.Trim(),
            IsActive = true, CreatedAt = VietnamTime.Now(), PasswordHash = "TEMP"
        };
        var passwordHash = _hasher.HashPassword(draftUser, model.Password);
        var draft = new RegistrationDraft(role, draftUser.DisplayName, draftUser.Email,
            model.PhoneNumber, model.PassportNumber, model.Nationality, passwordHash);

        var code = Random.Shared.Next(100000, 1000000).ToString();
        HttpContext.Session.SetString("UC1_REGISTER_DRAFT", System.Text.Json.JsonSerializer.Serialize(draft));
        HttpContext.Session.SetString("UC1_REGISTER_CODE", code);

        // The brief specifies simulated OTP/email verification; this code is demo-only and is not sent externally.
        return View("VerifyRegistration", new VerifyRegistrationVm { DemoCode = code });
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmRegistration(VerifyRegistrationVm model, CancellationToken ct)
    {
        var draftJson = HttpContext.Session.GetString("UC1_REGISTER_DRAFT");
        var expectedCode = HttpContext.Session.GetString("UC1_REGISTER_CODE");
        if (string.IsNullOrWhiteSpace(draftJson) || string.IsNullOrWhiteSpace(expectedCode))
            return RedirectToAction(nameof(Register));

        if (!string.Equals(model.VerificationCode?.Trim(), expectedCode, StringComparison.Ordinal))
        {
            ModelState.AddModelError(nameof(model.VerificationCode), "Verification code does not match.");
            model.DemoCode = expectedCode;
            return View("VerifyRegistration", model);
        }

        var draft = System.Text.Json.JsonSerializer.Deserialize<RegistrationDraft>(draftJson);
        if (draft is null) return RedirectToAction(nameof(Register));

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var user = new User
        {
            Role = draft.Role, DisplayName = draft.DisplayName, Email = draft.Email,
            PasswordHash = draft.PasswordHash, IsActive = true, CreatedAt = VietnamTime.Now()
        };
        _db.Set<User>().Add(user);
        await _db.SaveChangesAsync(ct);

        if (draft.Role == "LocalCustomer")
        {
            _db.Set<LocalCustomerProfile>().Add(new LocalCustomerProfile
            {
                UserId = user.UserId, PhoneNumber = draft.PhoneNumber!
            });
        }
        else
        {
            _db.Set<TouristProfile>().Add(new TouristProfile
            {
                UserId = user.UserId, PassportNumber = draft.PassportNumber!,
                Nationality = draft.Nationality!
            });
        }

        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        HttpContext.Session.Remove("UC1_REGISTER_DRAFT");
        HttpContext.Session.Remove("UC1_REGISTER_CODE");
        TempData["Success"] = "Account verified. Sign in to place your order.";
        return RedirectToAction(nameof(Login));
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        HttpContext.Session.Clear();
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    public IActionResult AccessDenied() => View();
}
