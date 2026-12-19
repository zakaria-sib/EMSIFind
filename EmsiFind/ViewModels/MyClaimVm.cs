using EmsiFind.Models;

namespace EmsiFind.ViewModels;

/// <summary>One of the current user's claims on "Mes réclamations".</summary>
public class MyClaimVm
{
    public int Id { get; set; }
    public ClaimStatus Status { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? Answer { get; set; }

    /// <summary>UTC, as stored. Display with AppDate.FormatDateTime (Moroccan time).</summary>
    public DateTime CreatedAtUtc { get; set; }

    public int ItemId { get; set; }
    public string ItemTitle { get; set; } = string.Empty;
    public ItemType ItemType { get; set; }
    public ItemStatus ItemStatus { get; set; }
    public string? ItemImagePath { get; set; }

    /// <summary>Poster's contact: filled ONLY when the claim is Accepted, so they can meet.</summary>
    public string? PosterFullName { get; set; }
    public string? PosterEmail { get; set; }
}
