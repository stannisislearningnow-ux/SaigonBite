using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using SaigonBite.Web.Data;
using SaigonBite.Web.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.IdleTimeout = TimeSpan.FromHours(2);
});

builder.Services.AddDbContext<SaigonBiteContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("SaigonBite")));

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.Cookie.Name = "SaigonBite.Auth";
        options.SlidingExpiration = true;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.Events.OnValidatePrincipal = async context =>
        {
            var idText = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(idText, out var userId))
            {
                context.RejectPrincipal();
                return;
            }
            var db = context.HttpContext.RequestServices.GetRequiredService<SaigonBiteContext>();
            var stillActive = await db.Users.AsNoTracking().AnyAsync(x => x.UserId == userId && x.IsActive);
            if (!stillActive) context.RejectPrincipal();
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddScoped<PricingService>();
builder.Services.AddScoped<PaymentStrategyFactory>();
builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<OrderWorkflowService>();
builder.Services.AddScoped<RevenueReportService>();
builder.Services.AddScoped<HubService>();
builder.Services.AddScoped<HubUtilizationReportService>();
builder.Services.AddScoped<AdminUserService>();
builder.Services.AddScoped<SystemSettingsService>();
builder.Services.AddScoped<VoucherAdminService>();
builder.Services.AddScoped<CatalogAdminService>();
builder.Services.AddScoped<DemoDataSeeder>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Browse}/{action=Index}/{id?}");

// Database-First: the schema is created by sql/01_Create_SaigonBite.sql.
// Demo users/sample menu are added only in Development; never seed demo accounts in Production.
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var seeder = scope.ServiceProvider.GetRequiredService<DemoDataSeeder>();
    await seeder.SeedAsync();
}

app.Run();
