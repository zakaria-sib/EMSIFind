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

    // GET /Items?q=&type=&categoryId=&locationId=&from=&to=&page=   ("Parcourir")
    public async Task<IActionResult> Index([FromQuery] ItemFilterVm filter)
    {
        var model = await itemService.SearchAsync(filter);
        model.Categories = await CategoryOptionsAsync();
        model.Locations = await LocationOptionsAsync();
        return View(model);
    }

    // GET /Items/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var result = await itemService.GetDetailsAsync(id, UserId, IsAdmin);
        return result.Succeeded ? View(result.Value) : Failure(result);
    }

    // GET /Items/Mine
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
                return RedirectToAction(nameof(Details), new { id = result.Value });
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
                return RedirectToAction(nameof(Details), new { id });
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
        form.CanSeeAnswer = current.Value.CanSeeAnswer;
        await FillListsAsync(form);
        return View(form);
    }

    // POST /Items/Close/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Close(int id, string? returnUrl = null)
    {
        var result = await itemService.CloseAsync(id, UserId, IsAdmin);
        if (!result.Succeeded)
        {
            return Failure(result);
        }

        TempData["Success"] = "L'objet a été clôturé.";
        // Back to the page the button was on (Mes objets or Détails); only local URLs.
        return Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction(nameof(Details), new { id });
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
        form.Categories = await CategoryOptionsAsync();
        form.Locations = await LocationOptionsAsync();
    }

    private async Task<List<SelectListItem>> CategoryOptionsAsync() =>
        (await lookupService.GetCategoriesAsync())
            .Select(c => new SelectListItem(c.Name, c.Id.ToString()))
            .ToList();

    private async Task<List<SelectListItem>> LocationOptionsAsync() =>
        (await lookupService.GetLocationsAsync())
            .Select(l => new SelectListItem(l.Name, l.Id.ToString()))
            .ToList();
}
