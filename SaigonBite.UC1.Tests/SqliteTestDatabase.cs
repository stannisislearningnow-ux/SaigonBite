using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SaigonBite.Web.Data;
using SaigonBite.Web.Data.Entities;

namespace SaigonBite.UC1.Tests;

/// <summary>
/// Isolated relational test database. SQLite in-memory supports the transactions
/// used by OrderService and OrderWorkflowService; EF InMemory does not.
/// </summary>
internal sealed class SqliteTestDatabase : IAsyncDisposable
{
    private readonly SqliteConnection _connection;

    private SqliteTestDatabase(SqliteConnection connection, SaigonBiteContext context)
    {
        _connection = connection;
        Context = context;
    }

    public SaigonBiteContext Context { get; }
    public User Customer { get; private set; } = null!;
    public User KitchenStaff { get; private set; } = null!;
    public User Shipper { get; private set; } = null!;
    public User Admin { get; private set; } = null!;
    public Hub Hub { get; private set; } = null!;
    public MenuItem MenuItem { get; private set; } = null!;

    public static async Task<SqliteTestDatabase> CreateAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<SaigonBiteContext>()
            .UseSqlite(connection)
            .EnableDetailedErrors()
            .Options;
        var context = new SaigonBiteContext(options);
        var fixture = new SqliteTestDatabase(connection, context);
        await context.Database.EnsureCreatedAsync();
        await fixture.SeedAsync();
        return fixture;
    }

    private async Task SeedAsync()
    {
        var now = DateTimeOffset.UtcNow;
        Customer = NewUser("LocalCustomer", "Test Customer", "customer@example.test", now);
        KitchenStaff = NewUser("KitchenStaff", "Test Kitchen", "kitchen@example.test", now);
        Shipper = NewUser("Shipper", "Test Shipper", "shipper@example.test", now);
        Admin = NewUser("SystemAdmin", "Test Admin", "admin@example.test", now);
        Context.Users.AddRange(Customer, KitchenStaff, Shipper, Admin);
        await Context.SaveChangesAsync();

        Hub = new Hub
        {
            Name = "Test Hub",
            District = "District 1",
            Address = "1 Test Street, Ho Chi Minh City",
            Capacity = 10,
            IsActive = true
        };
        Context.Hubs.Add(Hub);
        await Context.SaveChangesAsync();

        Context.KitchenStaffProfiles.Add(new KitchenStaffProfile
        {
            UserId = KitchenStaff.UserId,
            HubId = Hub.HubId
        });

        var brand = new Brand { Name = "Test Brand", IsActive = true };
        Context.Brands.Add(brand);
        await Context.SaveChangesAsync();

        Context.HubBrands.Add(new HubBrand { HubId = Hub.HubId, BrandId = brand.BrandId });
        MenuItem = new MenuItem
        {
            BrandId = brand.BrandId,
            Name = "Test Pho",
            Category = "Noodles",
            Description = "Test meal",
            Price = 80_000m,
            IsAvailable = true,
            IsActive = true
        };
        Context.MenuItems.Add(MenuItem);
        Context.SystemSettings.Add(new SystemSetting
        {
            SettingKey = "HeavyRain",
            SettingValue = "false",
            UpdatedAt = now
        });
        await Context.SaveChangesAsync();
    }

    public async Task<Order> AddOrderAsync(
        string status,
        string paymentMethod = "MoMo",
        int? assignedShipperId = null)
    {
        var order = new Order
        {
            OrderNumber = $"TEST-{Guid.NewGuid():N}"[..20],
            CustomerId = Customer.UserId,
            HubId = Hub.HubId,
            AssignedShipperId = assignedShipperId,
            PlacedAt = DateTimeOffset.UtcNow,
            Status = status,
            DeliveryAddress = "1 Test Street, Ho Chi Minh City",
            DistanceKm = 2m,
            LoadSnapshot = 0m,
            RainSnapshot = false,
            Subtotal = 80_000m,
            FoodTotal = 80_000m,
            DeliveryFee = 15_000m,
            RoundedTotal = 95_000m,
            PaymentMethod = paymentMethod
        };
        Context.Orders.Add(order);
        await Context.SaveChangesAsync();
        return order;
    }

    public async Task<Payment> AddPaymentAsync(Order order, string status = "AUTHORIZED")
    {
        var payment = new Payment
        {
            OrderId = order.OrderId,
            Method = order.PaymentMethod,
            Amount = order.RoundedTotal,
            Status = status,
            MockReference = $"TEST-{Guid.NewGuid():N}"[..24],
            PaidAt = status == "AUTHORIZED" ? DateTimeOffset.UtcNow : null,
            RefundedAmount = 0m
        };
        Context.Payments.Add(payment);
        await Context.SaveChangesAsync();
        return payment;
    }

    private static User NewUser(string role, string name, string email, DateTimeOffset createdAt)
        => new()
        {
            Role = role,
            DisplayName = name,
            Email = email,
            PasswordHash = "test-password-hash",
            IsActive = true,
            CreatedAt = createdAt
        };

    public async ValueTask DisposeAsync()
    {
        await Context.DisposeAsync();
        await _connection.DisposeAsync();
    }
}
