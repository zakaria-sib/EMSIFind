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

    // Unhandled exception (outside Development): UseExceptionHandler("/Home/Error").
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    // Empty error responses (404 from NotFound(), unknown URL, 400 ...):
    // UseStatusCodePagesWithReExecute("/Home/Status/{0}") keeps the status code and shows this page.
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Status(int id)
    {
        // Only re-executed requests come here with a real error; a direct visit is a 404.
        var code = id is >= 400 and < 600 ? id : 404;
        Response.StatusCode = code;
        return View(code);
    }
}
