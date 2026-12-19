using EmsiFind.Models;

namespace EmsiFind.ViewModels;

/// <summary>
/// Item details page, seen by any logged-in user. On purpose it has NO VerificationAnswer
/// (and no question either), and only the poster's FIRST name, never the email.
/// </summary>
public class ItemDetailsVm
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public ItemType Type { get; set; }
    public ItemStatus Status { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string LocationName { get; set; } = string.Empty;
    public DateOnly DateOccurred { get; set; }
    public string? ImagePath { get; set; }

    /// <summary>UTC, as stored. Display with AppDate.FormatDateTime (Moroccan time).</summary>
    public DateTime CreatedAtUtc { get; set; }

    public string PosterFirstName { get; set; } = string.Empty;

    /// <summary>The current user posted this item.</summary>
    public bool IsOwner { get; set; }

    /// <summary>Poster or Admin, and the item is still Open / ClaimPending.</summary>
    public bool CanManage { get; set; }

    /// <summary>Not the poster, item still Open / ClaimPending, and no pending claim of this user yet.</summary>
    public bool CanClaim { get; set; }

    /// <summary>The current user already has a Pending claim on this item.</summary>
    public bool HasPendingClaim { get; set; }

    /// <summary>Lost items: up to 4 visible (Open / ClaimPending) Found items that may be this one.</summary>
    public List<ItemCardVm> SuggestedMatches { get; set; } = [];

    public string ClaimButtonText => Type == ItemType.Found ? "C'est à moi" : "Je l'ai trouvé";
}
