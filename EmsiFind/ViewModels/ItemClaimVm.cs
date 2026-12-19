using EmsiFind.Models;

namespace EmsiFind.ViewModels;

/// <summary>A claim on one of the poster's items, shown on "Mes objets".</summary>
public class ItemClaimVm
{
    public int Id { get; set; }
    public ClaimStatus Status { get; set; }
    public string ClaimantFullName { get; set; } = string.Empty;

    /// <summary>Claimant's email: filled ONLY when the claim is Accepted, so they can meet.</summary>
    public string? ClaimantEmail { get; set; }

    public string Message { get; set; } = string.Empty;
    public string? Answer { get; set; }

    /// <summary>UTC, as stored. Display with AppDate.FormatDateTime (Moroccan time).</summary>
    public DateTime CreatedAtUtc { get; set; }

    /// <summary>
    /// Found items: does the given answer match the expected one (case, accents and spaces ignored)?
    /// Null for Lost items. Only an indicator: the poster decides.
    /// </summary>
    public bool? AnswerMatches { get; set; }
}
