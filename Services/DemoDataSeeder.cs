using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SaigonBite.Web.Data;
using SaigonBite.Web.Data.Entities;

namespace SaigonBite.Web.Services;

/// <summary>
/// Creates optional demo rows only when the corresponding tables are empty.
/// Do not use these sample accounts on a production deployment.
/// </summary>
public sealed class DemoDataSeeder
{
    private readonly SaigonBiteContext _db;
    public DemoDataSeeder(SaigonBiteContext db) => _db = db;

    public async Task SeedAsync(CancellationToken ct = default)
    {
        if (!await _db.Database.CanConnectAsync(ct))
            throw new InvalidOperationException("Cannot connect to SaigonBiteDb. Run sql/01_Create_SaigonBite.sql and check appsettings.json.");

        var hasHub = await _db.Set<Hub>().AnyAsync(ct);
        if (!hasHub)
        {
            var hub = new Hub { Name = "District 1 Hub", District = "District 1", Address = "12 Nguyen Hue, District 1, HCMC", Capacity = 20, IsActive = true };
            _db.Set<Hub>().Add(hub);
            await _db.SaveChangesAsync(ct);

            var pho = new Brand { Name = "Pho Express", Description = "Vietnamese noodle bowls", IsActive = true };
            var banhMi = new Brand { Name = "Banh Mi Corner", Description = "Vietnamese baguettes", IsActive = true };
            _db.Set<Brand>().AddRange(pho, banhMi);
            await _db.SaveChangesAsync(ct);

            _db.Set<HubBrand>().AddRange(
                new HubBrand { HubId = hub.HubId, BrandId = pho.BrandId },
                new HubBrand { HubId = hub.HubId, BrandId = banhMi.BrandId });
            _db.Set<MenuItem>().AddRange(
                new MenuItem { BrandId = pho.BrandId, Name = "Classic Beef Pho", Category = "Noodles", Description = "Beef broth, rice noodles and fresh herbs.", Price = 79_000m, IsAvailable = true, IsActive = true },
                new MenuItem { BrandId = banhMi.BrandId, Name = "Grilled Pork Banh Mi", Category = "Banh mi", Description = "Grilled pork, pickles and coriander.", Price = 45_000m, IsAvailable = true, IsActive = true },
                new MenuItem { BrandId = pho.BrandId, Name = "Lemongrass Chicken Bowl", Category = "Rice", Description = "Lemongrass chicken with steamed rice.", Price = 89_000m, IsAvailable = true, IsActive = true });
            await _db.SaveChangesAsync(ct);
        }

        if (!await _db.Set<SystemSetting>().AnyAsync(s => s.SettingKey == "HeavyRain", ct))
        {
            _db.Set<SystemSetting>().Add(new SystemSetting
            {
                SettingKey = "HeavyRain", SettingValue = "false", UpdatedAt = VietnamTime.Now()
            });
        }

        var hasher = new PasswordHasher<User>();
        var local = await _db.Set<User>().SingleOrDefaultAsync(u => u.Email == "local@saigonbite.test", ct);
        if (local is null)
        {
            local = new User
            {
                Role = "LocalCustomer",
                DisplayName = "Thinh (Demo Local)",
                Email = "local@saigonbite.test",
                IsActive = true,
                CreatedAt = VietnamTime.Now(),
                PasswordHash = "TEMP"
            };
            local.PasswordHash = hasher.HashPassword(local, "SaigonBite123!");
            _db.Set<User>().Add(local);
            await _db.SaveChangesAsync(ct);
            _db.Set<LocalCustomerProfile>().Add(new LocalCustomerProfile
            {
                UserId = local.UserId, PhoneNumber = "0912345678"
            });
        }

        var tourist = await _db.Set<User>().SingleOrDefaultAsync(u => u.Email == "tourist@saigonbite.test", ct);
        if (tourist is null)
        {
            tourist = new User
            {
                Role = "ForeignTourist",
                DisplayName = "Alex (Demo Tourist)",
                Email = "tourist@saigonbite.test",
                IsActive = true,
                CreatedAt = VietnamTime.Now(),
                PasswordHash = "TEMP"
            };
            tourist.PasswordHash = hasher.HashPassword(tourist, "SaigonBite123!");
            _db.Set<User>().Add(tourist);
            await _db.SaveChangesAsync(ct);
            _db.Set<TouristProfile>().Add(new TouristProfile
            {
                UserId = tourist.UserId, PassportNumber = "TST12345", Nationality = "Demo"
            });
        }

        await _db.SaveChangesAsync(ct);

        var hubForStaff = await _db.Set<Hub>().OrderBy(h => h.HubId).FirstOrDefaultAsync(ct);
        if (hubForStaff is not null)
        {
            var kitchen = await EnsureDemoUserAsync("kitchen@saigonbite.test", "Demo Kitchen Staff", "KitchenStaff", hasher, ct);
            if (!await _db.Set<KitchenStaffProfile>().AnyAsync(x => x.UserId == kitchen.UserId, ct))
                _db.Set<KitchenStaffProfile>().Add(new KitchenStaffProfile { UserId = kitchen.UserId, HubId = hubForStaff.HubId });
        }
        await EnsureDemoUserAsync("shipper@saigonbite.test", "Demo Shipper", "Shipper", hasher, ct);
        await EnsureDemoUserAsync("admin@saigonbite.test", "Demo Admin", "SystemAdmin", hasher, ct);
        await _db.SaveChangesAsync(ct);
    }

    private async Task<User> EnsureDemoUserAsync(
        string email, string displayName, string role, PasswordHasher<User> hasher, CancellationToken ct)
    {
        var existing = await _db.Set<User>().SingleOrDefaultAsync(u => u.Email == email, ct);
        if (existing is not null) return existing;

        var user = new User
        {
            Role = role,
            DisplayName = displayName,
            Email = email,
            IsActive = true,
            CreatedAt = VietnamTime.Now(),
            PasswordHash = "TEMP"
        };
        user.PasswordHash = hasher.HashPassword(user, "SaigonBite123!");
        _db.Set<User>().Add(user);
        await _db.SaveChangesAsync(ct);
        return user;
    }
}
