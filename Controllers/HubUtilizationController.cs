using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaigonBite.Web.Services;
using SaigonBite.Web.ViewModels;

namespace SaigonBite.Web.Controllers;

[Authorize(Roles = "SystemAdmin")]
public sealed class HubUtilizationController : Controller
{
    private readonly HubUtilizationReportService _reports;

    public HubUtilizationController(HubUtilizationReportService reports) => _reports = reports;

    public async Task<IActionResult> Index(DateOnly? from, DateOnly? to, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(VietnamTime.Now().DateTime);
        var start = from ?? today.AddDays(-6);
        var end = to ?? today;
        try
        {
            return View(new HubUtilizationVm { Report = await _reports.BuildAsync(start, end, ct) });
        }
        catch (DomainException ex)
        {
            TempData["Error"] = ex.Message;
            return View(new HubUtilizationVm
            {
                Report = await _reports.BuildAsync(today, today, ct)
            });
        }
    }
}
