using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SaigonBite.Web.Data.Entities;
using SaigonBite.Web.Models;
using SaigonBite.Web.Services;
using Xunit;

namespace SaigonBite.UC1.Tests;

public sealed class AdminManagementServiceTests
{
    [Fact]
    public async Task Brand_can_be_created_updated_and_soft_deactivated()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        var service = new CatalogAdminService(db.Context);
        var id = await service.CreateBrandAsync(new BrandCommand("Banh Mi Corner", "Baguettes"));
        await service.UpdateBrandAsync(id, new BrandCommand("Banh Mi House", "Updated description"));
        await service.SetBrandActiveAsync(id, false);
        var brand = await db.Context.Brands.SingleAsync(x => x.BrandId == id);
        Assert.Equal("Banh Mi House", brand.Name);
        Assert.False(brand.IsActive);
    }

    [Fact]
    public async Task Duplicate_brand_name_is_rejected()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        var service = new CatalogAdminService(db.Context);
        await Assert.ThrowsAsync<DomainException>(() => service.CreateBrandAsync(new BrandCommand("Test Brand", null)));
    }

    [Fact]
    public async Task Menu_item_can_be_created_and_deactivated_without_deleting_it()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        var service = new CatalogAdminService(db.Context);
        var id = await service.CreateMenuItemAsync(new MenuItemCommand(
            db.MenuItem.BrandId, "New Pho", "Noodles", "Soup", 90_000m, true));
        await service.SetMenuItemActiveAsync(id, false);
        var item = await db.Context.MenuItems.SingleAsync(x => x.MenuItemId == id);
        Assert.False(item.IsActive);
        Assert.False(item.IsAvailable);
    }

    [Fact]
    public async Task Negative_menu_item_price_is_rejected()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        var service = new CatalogAdminService(db.Context);
        await Assert.ThrowsAsync<DomainException>(() => service.CreateMenuItemAsync(new MenuItemCommand(
            db.MenuItem.BrandId, "Negative Pho", "Noodles", null, -1m, true)));
    }

    [Fact]
    public async Task Voucher_can_be_created_and_deactivated()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        var service = new VoucherAdminService(db.Context);
        var now = DateTimeOffset.UtcNow;
        var id = await service.CreateAsync(new VoucherCommand("welcome10", "PERCENT", 10m,
            30_000m, 100_000m, now.AddDays(-1), now.AddDays(30)));
        await service.SetActiveAsync(id, false);
        var voucher = await db.Context.Vouchers.SingleAsync(x => x.VoucherId == id);
        Assert.Equal("WELCOME10", voucher.Code);
        Assert.False(voucher.IsActive);
    }

    [Fact]
    public async Task Voucher_percentage_above_one_hundred_is_rejected()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        var service = new VoucherAdminService(db.Context);
        var now = DateTimeOffset.UtcNow;
        await Assert.ThrowsAsync<DomainException>(() => service.CreateAsync(new VoucherCommand(
            "BADPERCENT", "PERCENT", 101m, 100_000m, 0m, now, now.AddDays(1))));
    }

    [Fact]
    public async Task Voucher_end_before_start_is_rejected()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        var service = new VoucherAdminService(db.Context);
        var now = DateTimeOffset.UtcNow;
        await Assert.ThrowsAsync<DomainException>(() => service.CreateAsync(new VoucherCommand(
            "BADDATE", "FIXED", 10_000m, 10_000m, 0m, now.AddDays(2), now.AddDays(1))));
    }

    [Fact]
    public async Task Heavy_rain_setting_is_updated_and_read_back()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        var service = new SystemSettingsService(db.Context);
        await service.SetHeavyRainAsync(true);
        var enabled = await service.GetHeavyRainAsync();
        Assert.True(enabled.Enabled);
        Assert.NotNull(enabled.UpdatedAt);
        await service.SetHeavyRainAsync(false);
        Assert.False((await service.GetHeavyRainAsync()).Enabled);
    }

    [Fact]
    public async Task Admin_can_create_kitchen_staff_with_hashed_password_and_hub_profile()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        var service = new AdminUserService(db.Context);
        var id = await service.CreateAsync(new AdminUserCommand(
            "KitchenStaff", "New Kitchen Staff", "new.kitchen@example.test", null,
            null, null, db.Hub.HubId, "SaigonTest123!"));
        var user = await db.Context.Users.SingleAsync(x => x.UserId == id);
        var profile = await db.Context.KitchenStaffProfiles.SingleAsync(x => x.UserId == id);
        var result = new PasswordHasher<SaigonBite.Web.Data.Entities.User>()
            .VerifyHashedPassword(user, user.PasswordHash, "SaigonTest123!");
        Assert.Equal(PasswordVerificationResult.Success, result);
        Assert.Equal(db.Hub.HubId, profile.HubId);
    }

    [Fact]
    public async Task Admin_user_creation_does_not_bypass_customer_registration_verification()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        var service = new AdminUserService(db.Context);
        await Assert.ThrowsAsync<DomainException>(() => service.CreateAsync(new AdminUserCommand(
            "LocalCustomer", "New Customer", null, "0912345678", null, null,
            null, "SaigonTest123!")));
    }

    [Fact]
    public async Task Admin_user_deactivation_is_soft_and_preserves_order_reference()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        var order = await db.AddOrderAsync("Placed");
        var service = new AdminUserService(db.Context);
        await service.SetActiveAsync(db.Customer.UserId, db.Admin.UserId, false);
        Assert.False((await db.Context.Users.SingleAsync(x => x.UserId == db.Customer.UserId)).IsActive);
        Assert.True(await db.Context.Orders.AnyAsync(x => x.OrderId == order.OrderId));
    }

    [Fact]
    public async Task Admin_cannot_deactivate_own_account_or_last_admin()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        var service = new AdminUserService(db.Context);
        await Assert.ThrowsAsync<DomainException>(() => service.SetActiveAsync(
            db.Admin.UserId, db.Admin.UserId, false));
        await Assert.ThrowsAsync<DomainException>(() => service.SetActiveAsync(
            db.Admin.UserId, db.Customer.UserId, false));
    }

    [Fact]
    public async Task Inactive_menu_item_without_order_history_can_be_permanently_deleted()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        var service = new CatalogAdminService(db.Context);
        var id = await service.CreateMenuItemAsync(new MenuItemCommand(
            db.MenuItem.BrandId, "Unused Pho", "Noodles", null, 75_000m, true));
        await service.SetMenuItemActiveAsync(id, false);

        await service.DeleteMenuItemPermanentlyAsync(id);

        Assert.False(await db.Context.MenuItems.AnyAsync(x => x.MenuItemId == id));
    }

    [Fact]
    public async Task Menu_item_used_in_order_history_cannot_be_permanently_deleted()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        var service = new CatalogAdminService(db.Context);
        var id = await service.CreateMenuItemAsync(new MenuItemCommand(
            db.MenuItem.BrandId, "Historical Pho", "Noodles", null, 75_000m, true));
        await service.SetMenuItemActiveAsync(id, false);
        var order = await db.AddOrderAsync("Placed");
        db.Context.OrderLines.Add(new OrderLine
        {
            OrderId = order.OrderId,
            MenuItemId = id,
            ItemNameSnapshot = "Historical Pho",
            CategorySnapshot = "Noodles",
            UnitPriceSnapshot = 75_000m,
            Quantity = 1,
            LineTotal = 75_000m
        });
        await db.Context.SaveChangesAsync();

        await Assert.ThrowsAsync<DomainException>(() => service.DeleteMenuItemPermanentlyAsync(id));
        Assert.True(await db.Context.MenuItems.AnyAsync(x => x.MenuItemId == id));
    }

    [Fact]
    public async Task Active_menu_item_must_be_deactivated_before_permanent_deletion()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        var service = new CatalogAdminService(db.Context);
        await Assert.ThrowsAsync<DomainException>(() => service.DeleteMenuItemPermanentlyAsync(db.MenuItem.MenuItemId));
        Assert.True(await db.Context.MenuItems.AnyAsync(x => x.MenuItemId == db.MenuItem.MenuItemId));
    }

    [Fact]
    public async Task Inactive_brand_without_menu_items_can_be_permanently_deleted_and_hub_links_are_removed()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        var service = new CatalogAdminService(db.Context);
        var brand = new SaigonBite.Web.Data.Entities.Brand
        {
            Name = "Unused Brand",
            Description = "No menu items",
            IsActive = true
        };
        db.Context.Brands.Add(brand);
        await db.Context.SaveChangesAsync();
        db.Context.HubBrands.Add(new SaigonBite.Web.Data.Entities.HubBrand
        {
            HubId = db.Hub.HubId,
            BrandId = brand.BrandId
        });
        await db.Context.SaveChangesAsync();
        await service.SetBrandActiveAsync(brand.BrandId, false);

        await service.DeleteBrandPermanentlyAsync(brand.BrandId);

        Assert.False(await db.Context.Brands.AnyAsync(x => x.BrandId == brand.BrandId));
        Assert.False(await db.Context.HubBrands.AnyAsync(x => x.BrandId == brand.BrandId));
    }

    [Fact]
    public async Task Brand_with_menu_items_cannot_be_permanently_deleted()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        var service = new CatalogAdminService(db.Context);
        await service.SetBrandActiveAsync(db.MenuItem.BrandId, false);

        await Assert.ThrowsAsync<DomainException>(() => service.DeleteBrandPermanentlyAsync(db.MenuItem.BrandId));
        Assert.True(await db.Context.Brands.AnyAsync(x => x.BrandId == db.MenuItem.BrandId));
    }
}
