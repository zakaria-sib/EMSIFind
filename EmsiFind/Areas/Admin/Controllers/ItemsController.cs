using EmsiFind.Models;
using EmsiFind.Services;
using EmsiFind.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmsiFind.Areas.Admin.Controllers;

/// <summary>Admin moderation: every item whatever its status, and deletion.</summary>
[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class ItemsController(IAdminItemService adminItemService) : Controller
{
    private bool IsAdmin => User.IsInRole(AppRoles.Admin);

    // GET /Admin/Items?status=&type=&q=&page=
    public async Task<IActionResult> Index([FromQuery] AdminItemFilterVm filter)
    {
        return View(await adminItemService.SearchAsync(filter));
    }

    // GET /Admin/Items/Delete/5  (confirmation page)
    public async Task<IActionResult> Delete(int id)
    {
        var result = await adminItemService.GetForDeleteAsync(id, IsAdmin);
        return result.Error switch
        {
            ServiceError.None => View(result.Value),
            ServiceError.Forbidden => Forbid(),
            _ => NotFound()
        };
    }

    // POST /Admin/Items/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await adminItemService.DeleteAsync(id, IsAdmin);
        switch (result.Error)
        {
            case ServiceError.NotFound:
                return NotFound();
            case ServiceError.Forbidden:
                return Forbid();
        }

        TempData["Success"] = "L'objet et ses réclamations ont été supprimés.";
        return RedirectToAction(nameof(Index));
    }
}
