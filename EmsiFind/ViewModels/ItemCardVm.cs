using EmsiFind.Models;

namespace EmsiFind.ViewModels;

/// <summary>An item as shown in a card (Parcourir, home page). No verification data.</summary>
public class ItemCardVm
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
}
