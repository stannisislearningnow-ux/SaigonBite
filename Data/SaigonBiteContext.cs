using Microsoft.EntityFrameworkCore;
using SaigonBite.Web.Data.Entities;

namespace SaigonBite.Web.Data;

/// <summary>
/// EF Core mapping for the SQL Server Database-First schema supplied with this starter.
/// The SQL script remains the schema source of truth; no migrations are used by this project.
/// </summary>
public sealed class SaigonBiteContext : DbContext
{
    public SaigonBiteContext(DbContextOptions<SaigonBiteContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<LocalCustomerProfile> LocalCustomerProfiles => Set<LocalCustomerProfile>();
    public DbSet<TouristProfile> TouristProfiles => Set<TouristProfile>();
    public DbSet<Hub> Hubs => Set<Hub>();
    public DbSet<KitchenStaffProfile> KitchenStaffProfiles => Set<KitchenStaffProfile>();
    public DbSet<Brand> Brands => Set<Brand>();
    public DbSet<HubBrand> HubBrands => Set<HubBrand>();
    public DbSet<MenuItem> MenuItems => Set<MenuItem>();
    public DbSet<Voucher> Vouchers => Set<Voucher>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderLine> OrderLines => Set<OrderLine>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<OrderStatusHistory> OrderStatusHistories => Set<OrderStatusHistory>();
    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(e =>
        {
            e.ToTable("Users"); e.HasKey(x => x.UserId);
            e.Property(x => x.Role).HasMaxLength(30).IsRequired();
            e.Property(x => x.DisplayName).HasMaxLength(100).IsRequired();
            e.Property(x => x.Email).HasMaxLength(255);
            e.Property(x => x.PasswordHash).HasMaxLength(500).IsRequired();
            e.HasIndex(x => x.Email).IsUnique().HasFilter("[Email] IS NOT NULL");
        });

        modelBuilder.Entity<LocalCustomerProfile>(e =>
        {
            e.ToTable("LocalCustomerProfiles"); e.HasKey(x => x.UserId);
            e.Property(x => x.PhoneNumber).HasColumnType("varchar(10)").IsRequired();
            e.HasIndex(x => x.PhoneNumber).IsUnique();
            e.HasOne<User>().WithOne().HasForeignKey<LocalCustomerProfile>(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<TouristProfile>(e =>
        {
            e.ToTable("TouristProfiles"); e.HasKey(x => x.UserId);
            e.Property(x => x.PassportNumber).HasColumnType("varchar(9)").IsRequired();
            e.Property(x => x.Nationality).HasMaxLength(80).IsRequired();
            e.HasIndex(x => x.PassportNumber).IsUnique();
            e.HasOne<User>().WithOne().HasForeignKey<TouristProfile>(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Hub>(e =>
        {
            e.ToTable("Hubs"); e.HasKey(x => x.HubId);
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.District).HasMaxLength(80).IsRequired();
            e.Property(x => x.Address).HasMaxLength(255).IsRequired();
        });

        modelBuilder.Entity<KitchenStaffProfile>(e =>
        {
            e.ToTable("KitchenStaffProfiles"); e.HasKey(x => x.UserId);
            e.HasOne<User>().WithOne().HasForeignKey<KitchenStaffProfile>(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Hub>().WithMany().HasForeignKey(x => x.HubId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Brand>(e =>
        {
            e.ToTable("Brands"); e.HasKey(x => x.BrandId);
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.Description).HasMaxLength(500);
        });

        modelBuilder.Entity<HubBrand>(e =>
        {
            e.ToTable("HubBrands"); e.HasKey(x => new { x.HubId, x.BrandId });
            e.HasOne<Hub>().WithMany().HasForeignKey(x => x.HubId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Brand>().WithMany().HasForeignKey(x => x.BrandId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<MenuItem>(e =>
        {
            e.ToTable("MenuItems"); e.HasKey(x => x.MenuItemId);
            e.Property(x => x.Name).HasMaxLength(120).IsRequired();
            e.Property(x => x.Category).HasMaxLength(80).IsRequired();
            e.Property(x => x.Description).HasMaxLength(500);
            e.Property(x => x.Price).HasColumnType("decimal(12,2)");
            e.HasOne<Brand>().WithMany().HasForeignKey(x => x.BrandId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Voucher>(e =>
        {
            e.ToTable("Vouchers"); e.HasKey(x => x.VoucherId);
            e.Property(x => x.Code).HasMaxLength(40).IsRequired();
            e.Property(x => x.Type).HasColumnType("varchar(10)").IsRequired();
            e.Property(x => x.Value).HasColumnType("decimal(12,2)");
            e.Property(x => x.MaxDiscount).HasColumnType("decimal(12,2)");
            e.Property(x => x.MinSubtotal).HasColumnType("decimal(12,2)");
            e.HasIndex(x => x.Code).IsUnique();
        });

        modelBuilder.Entity<Order>(e =>
        {
            e.ToTable("Orders"); e.HasKey(x => x.OrderId);
            e.Property(x => x.OrderNumber).HasMaxLength(30).IsRequired();
            e.Property(x => x.Status).HasMaxLength(30).IsRequired();
            e.Property(x => x.DeliveryAddress).HasMaxLength(500).IsRequired();
            e.Property(x => x.DeliveryNote).HasMaxLength(500);
            e.Property(x => x.DistanceKm).HasColumnType("decimal(7,2)");
            e.Property(x => x.LoadSnapshot).HasColumnType("decimal(7,4)");
            e.Property(x => x.Subtotal).HasColumnType("decimal(12,2)");
            e.Property(x => x.QuietKitchenDiscount).HasColumnType("decimal(12,2)");
            e.Property(x => x.VoucherDiscount).HasColumnType("decimal(12,2)");
            e.Property(x => x.FoodTotal).HasColumnType("decimal(12,2)");
            e.Property(x => x.DeliveryFee).HasColumnType("decimal(12,2)");
            e.Property(x => x.RushSurcharge).HasColumnType("decimal(12,2)");
            e.Property(x => x.RainSurcharge).HasColumnType("decimal(12,2)");
            e.Property(x => x.RoundedTotal).HasColumnType("decimal(12,2)");
            e.Property(x => x.PaymentMethod).HasMaxLength(40).IsRequired();
            e.Property(x => x.VoucherCodeSnapshot).HasMaxLength(40);
            e.Property(x => x.VoucherTypeSnapshot).HasColumnType("varchar(10)");
            e.Property(x => x.VoucherValueSnapshot).HasColumnType("decimal(12,2)");
            e.Property(x => x.VoucherMaxSnapshot).HasColumnType("decimal(12,2)");
            e.Property(x => x.VoucherMinSnapshot).HasColumnType("decimal(12,2)");
            e.HasIndex(x => x.OrderNumber).IsUnique();
            e.HasIndex(x => new { x.HubId, x.Status });
            e.HasIndex(x => new { x.CustomerId, x.PlacedAt });
            e.HasOne<User>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<User>().WithMany().HasForeignKey(x => x.AssignedShipperId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Hub>().WithMany().HasForeignKey(x => x.HubId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Voucher>().WithMany().HasForeignKey(x => x.VoucherId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrderLine>(e =>
        {
            e.ToTable("OrderLines"); e.HasKey(x => x.OrderLineId);
            e.Property(x => x.ItemNameSnapshot).HasMaxLength(120).IsRequired();
            e.Property(x => x.CategorySnapshot).HasMaxLength(80).IsRequired();
            e.Property(x => x.UnitPriceSnapshot).HasColumnType("decimal(12,2)");
            e.Property(x => x.LineTotal).HasColumnType("decimal(12,2)");
            e.HasIndex(x => x.OrderId);
            e.HasOne<Order>().WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<MenuItem>().WithMany().HasForeignKey(x => x.MenuItemId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Payment>(e =>
        {
            e.ToTable("Payments"); e.HasKey(x => x.PaymentId);
            e.Property(x => x.Method).HasMaxLength(40).IsRequired();
            e.Property(x => x.Amount).HasColumnType("decimal(12,2)");
            e.Property(x => x.Status).HasMaxLength(30).IsRequired();
            e.Property(x => x.MockReference).HasMaxLength(80);
            e.Property(x => x.RefundedAmount).HasColumnType("decimal(12,2)");
            e.HasIndex(x => x.OrderId).IsUnique();
            e.HasOne<Order>().WithOne().HasForeignKey<Payment>(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrderStatusHistory>(e =>
        {
            e.ToTable("OrderStatusHistories"); e.HasKey(x => x.StatusHistoryId);
            e.Property(x => x.FromStatus).HasMaxLength(30);
            e.Property(x => x.ToStatus).HasMaxLength(30).IsRequired();
            e.Property(x => x.Reason).HasMaxLength(500);
            e.HasIndex(x => new { x.OrderId, x.ChangedAt });
            e.HasOne<Order>().WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<User>().WithMany().HasForeignKey(x => x.ChangedByUserId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<SystemSetting>(e =>
        {
            e.ToTable("SystemSettings"); e.HasKey(x => x.SettingKey);
            e.Property(x => x.SettingKey).HasMaxLength(100).IsRequired();
            e.Property(x => x.SettingValue).HasMaxLength(200).IsRequired();
        });
    }
}
