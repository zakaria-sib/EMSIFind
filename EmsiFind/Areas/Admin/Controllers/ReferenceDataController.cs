using EmsiFind.Infrastructure;
using EmsiFind.Models;
using EmsiFind.Services;
using EmsiFind.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmsiFind.Areas.Admin.Controllers;

/// <summary>
/// Shared Index / Create / Edit / Delete for categories and locations. The two concrete
/// controllers only say which list they manage. Views: Areas/Admin/Views/Shared/Reference*.cshtml.
/// </summary>
[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public abstract class ReferenceDataController(IReferenceDataService service) : Controller
{
    protected abstract ReferenceKind Kind { get; }

    private ReferenceText Text => ReferenceText.For(Kind);

    // GET /Admin/Categories
    public async Task<IActionResult> Index()
    {
        var model = new ReferenceListVm { Kind = Kind, Rows = await service.GetAllAsync(Kind) };
        return View("ReferenceIndex", model);
    }

    // GET /Admin/Categories/Create
    public IActionResult Create()
    {
        return View("ReferenceForm", new ReferenceFormVm { Kind = Kind });
    }

    // POST /Admin/Categories/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ReferenceFormVm form)
    {
        form.Id = 0;
        form.Kind = Kind;
        if (!ModelState.IsValid)
        {
            return View("ReferenceForm", form);
        }

        var result = await service.CreateAsync(Kind, form.Name);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(nameof(form.Name), result.Message!);
            return View("ReferenceForm", form);
        }

        TempData["Success"] = Text.Created;
        return RedirectToAction(nameof(Index));
    }

    // GET /Admin/Categories/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var result = await service.GetForEditAsync(Kind, id);
        return result.Succeeded ? View("ReferenceForm", result.Value) : NotFound();
    }

    // POST /Admin/Categories/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ReferenceFormVm form)
    {
        form.Id = id;
        form.Kind = Kind;
        if (!ModelState.IsValid)
        {
            return View("ReferenceForm", form);
        }

        var result = await service.UpdateAsync(Kind, id, form.Name);
        if (result.Error == ServiceError.NotFound)
        {
            return NotFound();
        }
        if (!result.Succeeded)
        {
            ModelState.AddModelError(nameof(form.Name), result.Message!);
            return View("ReferenceForm", form);
        }

        TempData["Success"] = Text.Updated;
        return RedirectToAction(nameof(Index));
    }

    // GET /Admin/Categories/Delete/5  (confirmation page)
    public async Task<IActionResult> Delete(int id)
    {
        var result = await service.GetForDeleteAsync(Kind, id);
        return result.Succeeded ? View("ReferenceDelete", result.Value) : NotFound();
    }

    // POST /Admin/Categories/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await service.DeleteAsync(Kind, id);
        switch (result.Error)
        {
            case ServiceError.NotFound:
                return NotFound();
            case ServiceError.Rule:
                TempData["Error"] = result.Message;
                break;
            default:
                TempData["Success"] = Text.Deleted;
                break;
        }
        return RedirectToAction(nameof(Index));
    }
}

[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class CategoriesController(IReferenceDataService service) : ReferenceDataController(service)
{
    protected override ReferenceKind Kind => ReferenceKind.Category;
}

[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class LocationsController(IReferenceDataService service) : ReferenceDataController(service)
{
    protected override ReferenceKind Kind => ReferenceKind.Location;
}
