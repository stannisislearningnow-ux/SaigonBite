using Microsoft.AspNetCore.Mvc;

namespace SaigonBite.Web.Controllers;

public sealed class HomeController : Controller
{
    [Route("/Home/Error")]
    public IActionResult Error() => View();
}
