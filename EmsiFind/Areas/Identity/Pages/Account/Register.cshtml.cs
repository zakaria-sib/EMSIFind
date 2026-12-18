using System.ComponentModel.DataAnnotations;
using EmsiFind.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace EmsiFind.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class RegisterModel(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    IConfiguration configuration,
    ILogger<RegisterModel> logger) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string? ReturnUrl { get; set; }

    /// <summary>Allowed email domain, from Registration:AllowedEmailDomain.</summary>
    public string AllowedDomain =>
        configuration["Registration:AllowedEmailDomain"]
        ?? throw new InvalidOperationException("Registration:AllowedEmailDomain is not configured.");

    public class InputModel
    {
        [Required(ErrorMessage = "Le nom complet est obligatoire.")]
        [StringLength(100, ErrorMessage = "Le nom complet ne doit pas dépasser {1} caractères.")]
        [Display(Name = "Nom complet")]
        public string FullName { get; set; } = string.Empty;

        [StringLength(20, ErrorMessage = "La filière ne doit pas dépasser {1} caractères.")]
        [Display(Name = "Filière / classe (ex. 4IIR)")]
        public string? Filiere { get; set; }

        [Required(ErrorMessage = "L'adresse e-mail est obligatoire.")]
        [EmailAddress(ErrorMessage = "L'adresse e-mail n'est pas valide.")]
        [Display(Name = "Adresse e-mail")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Le mot de passe est obligatoire.")]
        [StringLength(100, MinimumLength = 8,
            ErrorMessage = "Le mot de passe doit contenir entre {2} et {1} caractères.")]
        [DataType(DataType.Password)]
        [Display(Name = "Mot de passe")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "La confirmation du mot de passe est obligatoire.")]
        [DataType(DataType.Password)]
        [Display(Name = "Confirmer le mot de passe")]
        [Compare(nameof(Password), ErrorMessage = "Les deux mots de passe ne correspondent pas.")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    public void OnGet(string? returnUrl = null)
    {
        ReturnUrl = returnUrl;
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        returnUrl ??= Url.Content("~/");
        ReturnUrl = returnUrl;

        var email = Input.Email.Trim();
        if (!email.EndsWith("@" + AllowedDomain, StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError($"{nameof(Input)}.{nameof(Input.Email)}",
                $"Seules les adresses @{AllowedDomain} sont acceptées.");
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = Input.FullName.Trim(),
            Filiere = string.IsNullOrWhiteSpace(Input.Filiere) ? null : Input.Filiere.Trim()
        };

        var result = await userManager.CreateAsync(user, Input.Password);
        if (!result.Succeeded)
        {
            // DuplicateUserName and DuplicateEmail share the same French message: show it once.
            foreach (var description in result.Errors.Select(e => e.Description).Distinct())
            {
                ModelState.AddModelError(string.Empty, description);
            }
            return Page();
        }

        await userManager.AddToRoleAsync(user, AppRoles.Student);
        logger.LogInformation("New student account created: {UserId}", user.Id);

        await signInManager.SignInAsync(user, isPersistent: false);
        TempData["Success"] = $"Bienvenue sur EMSIFind, {user.FullName} !";
        return LocalRedirect(returnUrl);
    }
}
