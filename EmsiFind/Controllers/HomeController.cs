using System.Diagnostics;
using EmsiFind.Models;
using EmsiFind.Services;
using Microsoft.AspNetCore.Mvc;

namespace EmsiFind.Controllers;

public class HomeController(IItemService itemService) : Controller
{
    private const int LatestItemsCount = 6;

    // Public page (visitors too).
    public async Task<IActionResult> Index()
    {
        return View(await itemService.GetHomeAsync(LatestItemsCount));
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
