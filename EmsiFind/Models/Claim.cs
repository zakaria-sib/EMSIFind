using System.ComponentModel.DataAnnotations;

namespace EmsiFind.Models;

public class Claim
{
    public int Id { get; set; }

    [Required]
    [MaxLength(500)]
    public string Message { get; set; } = string.Empty;

    /// <summary>Answer to the item's verification question (Found items).</summary>
    [MaxLength(200)]
    public string? Answer { get; set; }

    public ClaimStatus Status { get; set; } = ClaimStatus.Pending;

    /// <summary>UTC, set by the server.</summary>
    public DateTime CreatedAt { get; set; }

    public int ItemId { get; set; }
    public Item Item { get; set; } = null!;

    [Required]
    public string ClaimantId { get; set; } = string.Empty;
    public ApplicationUser Claimant { get; set; } = null!;
}
