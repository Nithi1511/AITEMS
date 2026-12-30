using System.Diagnostics;
using AITEMS.Application.Abstractions;
using AITEMS.Application.Dashboard;
using AITEMS.Web.Models;
using AITEMS.Web.Models.Dashboard;
using AITEMS.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AITEMS.Web.Controllers;

public class HomeController(IDashboardService dashboard, IClock clock) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var firstName = User.FullName().Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? string.Empty;
        return View(DashboardViewModel.From(await dashboard.GetAsync(cancellationToken), clock.Now, firstName));
    }

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
