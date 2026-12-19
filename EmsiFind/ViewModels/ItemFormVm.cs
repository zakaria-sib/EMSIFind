using System.ComponentModel.DataAnnotations;
using EmsiFind.Infrastructure;
using EmsiFind.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace EmsiFind.ViewModels;

/// <summary>
/// Form to declare (Create) or edit an item. This is the poster's own page, so it may
/// carry the expected verification answer.
/// </summary>
public class ItemFormVm : IValidatableObject
{
    /// <summary>0 on Create, the item id on Edit.</summary>
    public int Id { get; set; }

    [Required(ErrorMessage = "Le titre est obligatoire.")]
    [StringLength(100, ErrorMessage = "Le titre ne doit pas dépasser {1} caractères.")]
    [Display(Name = "Titre")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "La description est obligatoire.")]
    [StringLength(1000, ErrorMessage = "La description ne doit pas dépasser {1} caractères.")]
    [Display(Name = "Description")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Indiquez si l'objet est perdu ou trouvé.")]
    [Display(Name = "Type")]
    public ItemType? Type { get; set; }

    [Required(ErrorMessage = "La catégorie est obligatoire.")]
    [Display(Name = "Catégorie")]
    public int? CategoryId { get; set; }

    [Required(ErrorMessage = "Le lieu est obligatoire.")]
    [Display(Name = "Lieu")]
    public int? LocationId { get; set; }

    [Required(ErrorMessage = "La date est obligatoire.")]
    [DataType(DataType.Date)]
    [Display(Name = "Date")]
    public DateOnly? DateOccurred { get; set; }

    [Display(Name = "Photo (facultative)")]
    public IFormFile? Photo { get; set; }

    [StringLength(200, ErrorMessage = "La question ne doit pas dépasser {1} caractères.")]
    [Display(Name = "Question de vérification")]
    public string? VerificationQuestion { get; set; }

    [StringLength(200, ErrorMessage = "La réponse ne doit pas dépasser {1} caractères.")]
    [Display(Name = "Réponse attendue")]
    public string? VerificationAnswer { get; set; }

    // ----- Display only (never bound from the form) -----

    /// <summary>Current photo on Edit.</summary>
    [BindNever]
    public string? ExistingImagePath { get; set; }

    [BindNever]
    public IEnumerable<SelectListItem> Categories { get; set; } = [];

    [BindNever]
    public IEnumerable<SelectListItem> Locations { get; set; } = [];

    /// <summary>False when an admin edits someone else's item: the answer is not sent to the page.</summary>
    [BindNever]
    public bool CanSeeAnswer { get; set; } = true;

    public bool IsEdit => Id != 0;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DateOccurred is { } date && date > AppDate.Today())
        {
            yield return new ValidationResult(
                "La date ne peut pas être dans le futur.", [nameof(DateOccurred)]);
        }

        // Question + answer are required for Found items only (ignored for Lost items).
        if (Type == ItemType.Found)
        {
            if (string.IsNullOrWhiteSpace(VerificationQuestion))
            {
                yield return new ValidationResult(
                    "La question de vérification est obligatoire pour un objet trouvé.",
                    [nameof(VerificationQuestion)]);
            }
            // On Edit an empty answer keeps the current one (checked again in ItemService).
            if (!IsEdit && string.IsNullOrWhiteSpace(VerificationAnswer))
            {
                yield return new ValidationResult(
                    "La réponse attendue est obligatoire pour un objet trouvé.",
                    [nameof(VerificationAnswer)]);
            }
        }
    }
}
