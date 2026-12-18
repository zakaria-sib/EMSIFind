using EmsiFind.Infrastructure;
using EmsiFind.Models;
using EmsiFind.Services;
using EmsiFind.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace EmsiFind.Controllers;

[Authorize]
public class ItemsController(
    IItemService itemService,
    ILookupService lookupService,
    UserManager<ApplicationUser> userManager) : Controller
{
    // Photos are limited to 5 MB by ImageStorageService (with a French message); the request
    // limit is higher so that a 5-10 MB photo still gets that message instead of an HTTP error.
    private const int MaxRequestBytes = 10 * 1024 * 1024;

    private string UserId => userManager.GetUserId(User)!;
    private bool IsAdmin => User.IsInRole(AppRoles.Admin);

    // GET /Items/Mine  (first version: Phase 3 and 4 complete it)
    public async Task<IActionResult> Mine()
    {
        return View(await itemService.GetMineAsync(UserId));
    }

    // GET /Items/Create
    public async Task<IActionResult> Create()
    {
        var form = new ItemFormVm { DateOccurred = AppDate.Today() };
        await FillListsAsync(form);
        return View(form);
    }

    // POST /Items/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
    public async Task<IActionResult> Create(ItemFormVm form)
    {
        if (ModelState.IsValid)
        {
            var result = await itemService.CreateAsync(form, UserId);
            if (result.Succeeded)
            {
                TempData["Success"] = "Votre objet a bien été publié.";
                return RedirectToAction(nameof(Mine));
            }
            ModelState.AddModelError(string.Empty, result.Message!);
        }

        await FillListsAsync(form);
        return View(form);
    }

    // GET /Items/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var result = await itemService.GetForEditAsync(id, UserId, IsAdmin);
        if (!result.Succeeded)
        {
            return Failure(result);
        }

        var form = result.Value!;
        await FillListsAsync(form);
        return View(form);
    }

    // POST /Items/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
    public async Task<IActionResult> Edit(int id, ItemFormVm form)
    {
        form.Id = id;

        if (ModelState.IsValid)
        {
            var result = await itemService.UpdateAsync(id, form, UserId, IsAdmin);
            if (result.Succeeded)
            {
                TempData["Success"] = "Les modifications ont été enregistrées.";
                return RedirectToAction(nameof(Mine));
            }
            if (result.Error != ServiceError.Rule)
            {
                return Failure(result);
            }
            ModelState.AddModelError(string.Empty, result.Message!);
        }

        // Redisplay: reload what the form does not post (current photo, real type).
        // This also re-checks ownership, so a non-owner never gets the form back.
        var current = await itemService.GetForEditAsync(id, UserId, IsAdmin);
        if (!current.Succeeded)
        {
            return Failure(current);
        }
        form.ExistingImagePath = current.Value!.ExistingImagePath;
        form.Type = current.Value.Type;
        await FillListsAsync(form);
        return View(form);
    }

    // POST /Items/Close/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Close(int id)
    {
        var result = await itemService.CloseAsync(id, UserId, IsAdmin);
        if (!result.Succeeded)
        {
            return Failure(result);
        }

        TempData["Success"] = "L'objet a été clôturé.";
        return RedirectToAction(nameof(Mine));
    }

    /// <summary>Maps a failed service result: 404, 403 (Forbid), or a French message.</summary>
    private IActionResult Failure(ServiceResult result)
    {
        switch (result.Error)
        {
            case ServiceError.NotFound:
                return NotFound();
            case ServiceError.Forbidden:
                return Forbid();
            default:
                TempData["Error"] = result.Message;
                return RedirectToAction(nameof(Mine));
        }
    }

    private async Task FillListsAsync(ItemFormVm form)
    {
        form.Categories = (await lookupService.GetCategoriesAsync())
            .Select(c => new SelectListItem(c.Name, c.Id.ToString()));
        form.Locations = (await lookupService.GetLocationsAsync())
            .Select(l => new SelectListItem(l.Name, l.Id.ToString()));
    }
}
