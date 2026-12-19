using EmsiFind.Models;
using EmsiFind.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmsiFind.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class DashboardController(IDashboardService dashboardService) : Controller
{
    // GET /Admin  (the navbar's "Administration" link)
    public async Task<IActionResult> Index()
    {
        return View(await dashboardService.GetAsync());
    }
}
