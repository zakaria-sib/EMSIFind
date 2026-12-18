using System.ComponentModel.DataAnnotations;
using EmsiFind.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace EmsiFind.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class LoginModel(
    SignInManager<ApplicationUser> signInManager,
    UserManager<ApplicationUser> userManager,
    ILogger<LoginModel> logger) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string? ReturnUrl { get; set; }

    public class InputModel
    {
        [Required(ErrorMessage = "L'adresse e-mail est obligatoire.")]
        [EmailAddress(ErrorMessage = "L'adresse e-mail n'est pas valide.")]
        [Display(Name = "Adresse e-mail")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Le mot de passe est obligatoire.")]
        [DataType(DataType.Password)]
        [Display(Name = "Mot de passe")]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Se souvenir de moi")]
        public bool RememberMe { get; set; }
    }

    public async Task OnGetAsync(string? returnUrl = null)
    {
        // Clear any external cookie to ensure a clean login process.
        await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
        ReturnUrl = returnUrl;
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        returnUrl ??= Url.Content("~/");
        ReturnUrl = returnUrl;

        if (!ModelState.IsValid)
        {
            return Page();
        }

        // lockoutOnFailure: true, otherwise the lockout options (5 attempts / 15 min) are never applied.
        var result = await signInManager.PasswordSignInAsync(
            Input.Email.Trim(), Input.Password, Input.RememberMe, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            logger.LogInformation("User logged in.");
            return LocalRedirect(returnUrl);
        }

        if (result.IsLockedOut)
        {
            logger.LogWarning("Account locked out.");
            ModelState.AddModelError(string.Empty, await LockedOutMessageAsync());
            return Page();
        }

        if (result.IsNotAllowed)
        {
            ModelState.AddModelError(string.Empty, "Ce compte n'est pas autorisé à se connecter.");
            return Page();
        }

        // Same message whether the email exists or not (no account enumeration).
        ModelState.AddModelError(string.Empty, "Adresse e-mail ou mot de passe incorrect.");
        return Page();
    }

    private async Task<string> LockedOutMessageAsync()
    {
        var user = await userManager.FindByEmailAsync(Input.Email.Trim());
        var lockoutEnd = user is null ? null : await userManager.GetLockoutEndDateAsync(user);
        if (lockoutEnd is { } end)
        {
            var minutes = (int)Math.Ceiling((end - DateTimeOffset.UtcNow).TotalMinutes);
            if (minutes > 0)
            {
                return $"Compte temporairement verrouillé après plusieurs tentatives échouées. " +
                       $"Réessayez dans {minutes} minute{(minutes > 1 ? "s" : "")}.";
            }
        }
        return "Compte temporairement verrouillé après plusieurs tentatives échouées. Réessayez plus tard.";
    }
}
