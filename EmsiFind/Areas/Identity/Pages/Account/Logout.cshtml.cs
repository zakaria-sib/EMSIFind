using EmsiFind.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace EmsiFind.Areas.Identity.Pages.Account;

/// <summary>
/// Replaces the default (English) Identity logout page.
/// GET only redirects home; signing out requires a POST with an anti-forgery token
/// (Razor Pages validate it automatically), sent by the navbar button.
/// </summary>
public class LogoutModel(SignInManager<ApplicationUser> signInManager, ILogger<LogoutModel> logger) : PageModel
{
    public IActionResult OnGet() => LocalRedirect("~/");

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        await signInManager.SignOutAsync();
        logger.LogInformation("User logged out.");
        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl : "~/");
    }
}
