using EmsiFind.Models;

namespace EmsiFind.ViewModels;

/// <summary>
/// One of the current user's items on "Mes objets", with its claims. This is the poster's own
/// page, so it may show the expected verification answer.
/// </summary>
public class MyItemVm
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public ItemType Type { get; set; }
    public ItemStatus Status { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string LocationName { get; set; } = string.Empty;
    public DateOnly DateOccurred { get; set; }
    public string? ImagePath { get; set; }

    /// <summary>UTC, as stored. Display with AppDate.FormatDateTime (Moroccan time).</summary>
    public DateTime CreatedAtUtc { get; set; }

    public string? VerificationQuestion { get; set; }
    public string? VerificationAnswer { get; set; }

    /// <summary>Pending claims first, then the others, oldest first.</summary>
    public List<ItemClaimVm> Claims { get; set; } = [];

    public bool CanEdit => Status is ItemStatus.Open or ItemStatus.ClaimPending;
    public int PendingClaimCount => Claims.Count(c => c.Status == ClaimStatus.Pending);
}
