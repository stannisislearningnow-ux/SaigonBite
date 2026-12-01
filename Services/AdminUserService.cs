using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SaigonBite.Web.Data;
using SaigonBite.Web.Data.Entities;
using SaigonBite.Web.Models;

namespace SaigonBite.Web.Services;

/// <summary>
/// Admin user CRUD. Role is intentionally immutable after creation so role-specific profile
/// rows cannot become inconsistent. Deactivation is soft and preserves order/history references.
/// </summary>
public sealed class AdminUserService
{
    private static readonly string[] AllowedRoles = ["LocalCustomer", "ForeignTourist", "KitchenStaff", "Shipper", "SystemAdmin"];
    private readonly SaigonBiteContext _db;
    private readonly PasswordHasher<User> _hasher = new();
    public AdminUserService(SaigonBiteContext db) => _db = db;

    public async Task<IReadOnlyList<AdminUserRow>> GetAllAsync(CancellationToken ct = default)
    {
        var users = await _db.Users.AsNoTracking().OrderBy(x => x.Role).ThenBy(x => x.DisplayName).ToListAsync(ct);
        var local = await _db.LocalCustomerProfiles.AsNoTracking().ToDictionaryAsync(x => x.UserId, x => x.PhoneNumber, ct);
        var tourists = await _db.TouristProfiles.AsNoTracking().ToDictionaryAsync(x => x.UserId, x => x, ct);
        var staff = await _db.KitchenStaffProfiles.AsNoTracking().ToDictionaryAsync(x => x.UserId, x => x.HubId, ct);
        var hubs = await _db.Hubs.AsNoTracking().ToDictionaryAsync(x => x.HubId, x => x.Name, ct);
        return users.Select(user => new AdminUserRow(
            user.UserId, user.Role, user.DisplayName, user.Email,
            local.GetValueOrDefault(user.UserId),
            tourists.GetValueOrDefault(user.UserId)?.PassportNumber,
            tourists.GetValueOrDefault(user.UserId)?.Nationality,
            staff.TryGetValue(user.UserId, out var hubId) ? hubs.GetValueOrDefault(hubId) : null,
            user.IsActive, user.CreatedAt)).ToList();
    }

    public async Task<AdminUserRow?> GetAsync(int userId, CancellationToken ct = default)
        => (await GetAllAsync(ct)).SingleOrDefault(x => x.UserId == userId);

    public async Task<IReadOnlyList<IdNameOption>> GetActiveHubsAsync(CancellationToken ct = default)
        => await _db.Hubs.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Name)
            .Select(x => new IdNameOption(x.HubId, x.Name)).ToListAsync(ct);

    public async Task<int> CreateAsync(AdminUserCommand command, CancellationToken ct = default)
    {
        Validate(command, creating: true);
        await ValidateUniquenessAsync(command, null, ct);
        if (command.Role == "KitchenStaff" && !await IsActiveHubAsync(command.HubId, ct))
            throw new DomainException("Kitchen Staff must be assigned to an active hub.");

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var user = new User
        {
            Role = command.Role, DisplayName = command.DisplayName.Trim(),
            Email = Clean(command.Email), IsActive = true,
            CreatedAt = VietnamTime.Now(), PasswordHash = "TEMP"
        };
        user.PasswordHash = _hasher.HashPassword(user, command.NewPassword!);
        _db.Users.Add(user);
        await _db.SaveChangesAsync(ct);

        AddProfile(user.UserId, command);
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return user.UserId;
    }

    public async Task UpdateAsync(int userId, AdminUserCommand command, CancellationToken ct = default)
    {
        var user = await _db.Users.SingleOrDefaultAsync(x => x.UserId == userId, ct)
            ?? throw new DomainException("User not found.");
        if (!string.Equals(user.Role, command.Role, StringComparison.Ordinal))
            throw new DomainException("A user's role cannot be changed after creation. Create a correctly typed account instead.");
        Validate(command, creating: false);
        await ValidateUniquenessAsync(command, userId, ct);
        if (user.Role == "KitchenStaff" && !await IsActiveHubAsync(command.HubId, ct))
            throw new DomainException("Kitchen Staff must be assigned to an active hub.");

        user.DisplayName = command.DisplayName.Trim();
        user.Email = Clean(command.Email);
        // Active status is changed only through SetActiveAsync, which protects the acting and last Admin accounts.
        if (!string.IsNullOrWhiteSpace(command.NewPassword))
            user.PasswordHash = _hasher.HashPassword(user, command.NewPassword);
        UpdateProfile(userId, command);
        await _db.SaveChangesAsync(ct);
    }

    public async Task SetActiveAsync(int userId, int actingAdminId, bool active, CancellationToken ct = default)
    {
        var actingAdmin = await _db.Users.AnyAsync(x => x.UserId == actingAdminId && x.Role == "SystemAdmin" && x.IsActive, ct);
        if (!actingAdmin) throw new DomainException("Only an active System Admin can change account status.");

        var user = await _db.Users.SingleOrDefaultAsync(x => x.UserId == userId, ct)
            ?? throw new DomainException("User not found.");
        if (!active)
        {
            if (userId == actingAdminId)
                throw new DomainException("You cannot deactivate your own currently signed-in account.");
            if (user.Role == "SystemAdmin")
            {
                var activeAdmins = await _db.Users.CountAsync(x => x.Role == "SystemAdmin" && x.IsActive, ct);
                if (activeAdmins <= 1)
                    throw new DomainException("The last active System Admin cannot be deactivated.");
            }
        }
        user.IsActive = active;
        await _db.SaveChangesAsync(ct);
    }

    private void AddProfile(int userId, AdminUserCommand command)
    {
        switch (command.Role)
        {
            case "LocalCustomer":
                _db.LocalCustomerProfiles.Add(new LocalCustomerProfile { UserId = userId, PhoneNumber = command.PhoneNumber! });
                break;
            case "ForeignTourist":
                _db.TouristProfiles.Add(new TouristProfile { UserId = userId, PassportNumber = command.PassportNumber!, Nationality = command.Nationality! });
                break;
            case "KitchenStaff":
                _db.KitchenStaffProfiles.Add(new KitchenStaffProfile { UserId = userId, HubId = command.HubId!.Value });
                break;
        }
    }

    private void UpdateProfile(int userId, AdminUserCommand command)
    {
        if (command.Role == "LocalCustomer")
        {
            var profile = _db.LocalCustomerProfiles.Local.SingleOrDefault(x => x.UserId == userId);
            profile ??= _db.LocalCustomerProfiles.SingleOrDefault(x => x.UserId == userId);
            if (profile is not null) profile.PhoneNumber = command.PhoneNumber!;
        }
        else if (command.Role == "ForeignTourist")
        {
            var profile = _db.TouristProfiles.Local.SingleOrDefault(x => x.UserId == userId);
            profile ??= _db.TouristProfiles.SingleOrDefault(x => x.UserId == userId);
            if (profile is not null)
            {
                profile.PassportNumber = command.PassportNumber!;
                profile.Nationality = command.Nationality!;
            }
        }
        else if (command.Role == "KitchenStaff")
        {
            var profile = _db.KitchenStaffProfiles.Local.SingleOrDefault(x => x.UserId == userId);
            profile ??= _db.KitchenStaffProfiles.SingleOrDefault(x => x.UserId == userId);
            if (profile is not null) profile.HubId = command.HubId!.Value;
        }
    }

    private async Task ValidateUniquenessAsync(AdminUserCommand command, int? exceptUserId, CancellationToken ct)
    {
        var email = Clean(command.Email);
        if (email is not null && await _db.Users.AnyAsync(x => (!exceptUserId.HasValue || x.UserId != exceptUserId.Value) && x.Email == email, ct))
            throw new DomainException("This email address is already used by another account.");
        if (command.Role == "LocalCustomer" && await _db.LocalCustomerProfiles.AnyAsync(x =>
            (!exceptUserId.HasValue || x.UserId != exceptUserId.Value) && x.PhoneNumber == command.PhoneNumber, ct))
            throw new DomainException("This phone number is already registered.");
        if (command.Role == "ForeignTourist" && await _db.TouristProfiles.AnyAsync(x =>
            (!exceptUserId.HasValue || x.UserId != exceptUserId.Value) && x.PassportNumber == command.PassportNumber, ct))
            throw new DomainException("This passport number is already registered.");
    }

    private async Task<bool> IsActiveHubAsync(int? hubId, CancellationToken ct)
        => hubId.HasValue && await _db.Hubs.AnyAsync(x => x.HubId == hubId.Value && x.IsActive, ct);

    private static void Validate(AdminUserCommand command, bool creating)
    {
        if (command is null || !AllowedRoles.Contains(command.Role))
            throw new DomainException("Select a supported account role.");
        if (creating && (command.Role is "LocalCustomer" or "ForeignTourist"))
            throw new DomainException("Customer accounts must use the customer registration and verification flow (FR13/BR18).");
        if (string.IsNullOrWhiteSpace(command.DisplayName) || command.DisplayName.Trim().Length > 100)
            throw new DomainException("Display name is required and must be 100 characters or fewer.");
        if (!string.IsNullOrWhiteSpace(command.Email) && !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(command.Email))
            throw new DomainException("Enter a valid email address.");
        if ((command.Role is "ForeignTourist" or "KitchenStaff" or "Shipper" or "SystemAdmin") && string.IsNullOrWhiteSpace(command.Email))
            throw new DomainException("An email address is required for this account role.");
        if (command.Role == "LocalCustomer" && (string.IsNullOrWhiteSpace(command.PhoneNumber) ||
            !Regex.IsMatch(command.PhoneNumber, @"^(03|05|07|08|09)\d{8}$")))
            throw new DomainException("Local Customer phone must be a valid 10-digit Vietnamese number.");
        if (command.Role == "ForeignTourist")
        {
            if (string.IsNullOrWhiteSpace(command.PassportNumber) || !Regex.IsMatch(command.PassportNumber, @"^[A-Za-z0-9]{6,9}$"))
                throw new DomainException("Tourist passport must contain 6-9 alphanumeric characters.");
            if (string.IsNullOrWhiteSpace(command.Nationality) || command.Nationality.Trim().Length > 80)
                throw new DomainException("Tourist nationality is required and must be 80 characters or fewer.");
        }
        if (creating && string.IsNullOrWhiteSpace(command.NewPassword))
            throw new DomainException("A password is required when creating an account.");
        if (!string.IsNullOrWhiteSpace(command.NewPassword) && command.NewPassword.Length < 8)
            throw new DomainException("Password must contain at least 8 characters.");
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
