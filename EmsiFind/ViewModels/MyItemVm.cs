using EmsiFind.Models;

namespace EmsiFind.ViewModels;

/// <summary>One of the current user's items on "Mes objets" (claims are added in Phase 4).</summary>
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

    public bool CanEdit => Status is ItemStatus.Open or ItemStatus.ClaimPending;
}
