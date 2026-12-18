namespace EmsiFind.ViewModels;

/// <summary>Home page: latest items and counters.</summary>
public class HomeVm
{
    public List<ItemCardVm> LatestItems { get; set; } = [];

    /// <summary>Items still searchable (Open or ClaimPending).</summary>
    public int OpenCount { get; set; }

    public int ReturnedCount { get; set; }
}
