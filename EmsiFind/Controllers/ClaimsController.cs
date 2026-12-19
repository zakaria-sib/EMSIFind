using EmsiFind.Models;
using EmsiFind.Services;
using EmsiFind.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace EmsiFind.Controllers;

[Authorize]
public class ClaimsController(IClaimService claimService, UserManager<ApplicationUser> userManager) : Controller
{
    private string UserId => userManager.GetUserId(User)!;

    // GET /Claims/Mine  ("Mes réclamations")
    public async Task<IActionResult> Mine()
    {
        return View(await claimService.GetMineAsync(UserId));
    }

    // GET /Claims/Create?itemId=5
    public async Task<IActionResult> Create(int itemId)
    {
        var result = await claimService.GetCreateFormAsync(itemId, UserId);
        if (!result.Succeeded)
        {
            return FailureForItem(result, itemId);
        }
        return View(result.Value);
    }

    // POST /Claims/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ClaimCreateVm form)
    {
        if (ModelState.IsValid)
        {
            var result = await claimService.CreateAsync(form.ItemId, UserId, form.Message, form.Answer);
            if (result.Succeeded)
            {
                TempData["Success"] = "Votre réclamation a été envoyée. Le déclarant va l'examiner.";
                return RedirectToAction(nameof(Mine));
            }
            if (result.Error != ServiceError.Rule)
            {
                return FailureForItem(result, form.ItemId);
            }
            ModelState.AddModelError(string.Empty, result.Message!);
        }

        // Redisplay: reload the item summary (this also re-checks that the claim is still allowed).
        var current = await claimService.GetCreateFormAsync(form.ItemId, UserId);
        if (!current.Succeeded)
        {
            return FailureForItem(current, form.ItemId);
        }
        var model = current.Value!;
        model.Message = form.Message;
        model.Answer = form.Answer;
        return View(model);
    }

    // POST /Claims/Accept/12
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Accept(int id)
    {
        var result = await claimService.AcceptAsync(id, UserId);
        return AfterDecision(result,
            "Réclamation acceptée : l'objet est marqué comme restitué. Contactez la personne pour le lui remettre.");
    }

    // POST /Claims/Reject/12
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id)
    {
        var result = await claimService.RejectAsync(id, UserId);
        return AfterDecision(result, "Réclamation refusée.");
    }

    /// <summary>Accept / Reject: 404, 403, or back to "Mes objets" with a message.</summary>
    private IActionResult AfterDecision(ServiceResult result, string successMessage)
    {
        switch (result.Error)
        {
            case ServiceError.NotFound:
                return NotFound();
            case ServiceError.Forbidden:
                return Forbid();
            case ServiceError.Rule:
                TempData["Error"] = result.Message;
                break;
            default:
                TempData["Success"] = successMessage;
                break;
        }
        return RedirectToAction("Mine", "Items");
    }

    /// <summary>Create: 404, 403, or back to the item's page with the French reason.</summary>
    private IActionResult FailureForItem(ServiceResult result, int itemId)
    {
        switch (result.Error)
        {
            case ServiceError.NotFound:
                return NotFound();
            case ServiceError.Forbidden:
                return Forbid();
            default:
                TempData["Error"] = result.Message;
                return RedirectToAction("Details", "Items", new { id = itemId });
        }
    }
}
