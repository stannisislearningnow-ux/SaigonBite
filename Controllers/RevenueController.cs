using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaigonBite.Web.Services;
using SaigonBite.Web.ViewModels;

namespace SaigonBite.Web.Controllers;

[Authorize(Roles = "SystemAdmin")]
public sealed class RevenueController : Controller
{
    private readonly RevenueReportService _reports;
    public RevenueController(RevenueReportService reports) => _reports = reports;

    public async Task<IActionResult> Index(DateOnly? from, DateOnly? to, CancellationToken ct)
    {
        var vietnamToday = DateOnly.FromDateTime(VietnamTime.Now().DateTime);
        var start = from ?? vietnamToday.AddDays(-7);
        var end = to ?? vietnamToday;
        try { return View(await _reports.BuildAsync(start, end, ct)); }
        catch (DomainException ex)
        {
            TempData["Error"] = ex.Message;
            return View(new RevenueReportVm { From = start, To = end });
        }
    }
}
