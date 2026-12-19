using System.ComponentModel.DataAnnotations;
using EmsiFind.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace EmsiFind.ViewModels;

/// <summary>
/// "Réclamer un objet" form. Shows a summary of the item and, for Found items, the verification
/// QUESTION. It never contains the expected answer.
/// </summary>
public class ClaimCreateVm
{
    [Required]
    public int ItemId { get; set; }

    [Required(ErrorMessage = "Le message est obligatoire.")]
    [StringLength(500, ErrorMessage = "Le message ne doit pas dépasser {1} caractères.")]
    [Display(Name = "Votre message")]
    public string Message { get; set; } = string.Empty;

    /// <summary>Answer to the verification question (required on Found items: checked by the service).</summary>
    [StringLength(200, ErrorMessage = "La réponse ne doit pas dépasser {1} caractères.")]
    [Display(Name = "Votre réponse")]
    public string? Answer { get; set; }

    // ----- Display only (loaded from the database, never bound from the form) -----

    [BindNever] public string ItemTitle { get; set; } = string.Empty;
    [BindNever] public ItemType ItemType { get; set; }
    [BindNever] public string? ItemImagePath { get; set; }
    [BindNever] public string CategoryName { get; set; } = string.Empty;
    [BindNever] public string LocationName { get; set; } = string.Empty;
    [BindNever] public DateOnly DateOccurred { get; set; }
    [BindNever] public string PosterFirstName { get; set; } = string.Empty;

    /// <summary>The question set by the finder (Found items). The answer is never loaded.</summary>
    [BindNever] public string? VerificationQuestion { get; set; }

    public bool AsksAnswer => ItemType == ItemType.Found && !string.IsNullOrWhiteSpace(VerificationQuestion);
}
