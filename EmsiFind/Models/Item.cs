using System.ComponentModel.DataAnnotations;

namespace EmsiFind.Models;

public class Item
{
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [MaxLength(1000)]
    public string Description { get; set; } = string.Empty;

    public ItemType Type { get; set; }

    public ItemStatus Status { get; set; } = ItemStatus.Open;

    /// <summary>Date the item was lost or found (no time part).</summary>
    public DateOnly DateOccurred { get; set; }

    /// <summary>Relative web path of the photo (e.g. "uploads/{guid}.jpg"), or null.</summary>
    [MaxLength(260)]
    public string? ImagePath { get; set; }

    /// <summary>Private question for Found items; only the real owner should know the answer.</summary>
    [MaxLength(200)]
    public string? VerificationQuestion { get; set; }

    /// <summary>Expected answer. Never send this to a view other than the poster's own pages.</summary>
    [MaxLength(200)]
    public string? VerificationAnswer { get; set; }

    /// <summary>UTC, set by the server.</summary>
    public DateTime CreatedAt { get; set; }

    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    public int LocationId { get; set; }
    public Location Location { get; set; } = null!;

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    public ICollection<Claim> Claims { get; set; } = new List<Claim>();
}
