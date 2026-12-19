namespace EmsiFind.ViewModels.Admin;

/// <summary>A label with a count, shown as a progress bar.</summary>
public record CountRow(string Name, int Count);

/// <summary>Admin dashboard. All counts come from GROUP BY / COUNT queries run in the database.</summary>
public class DashboardVm
{
    public int TotalItems { get; set; }
    public int OpenItems { get; set; }
    public int ClaimPendingItems { get; set; }
    public int ReturnedItems { get; set; }
    public int ClosedItems { get; set; }
    public int StudentCount { get; set; }

    /// <summary>Every category, with its item count (most used first).</summary>
    public List<CountRow> ItemsPerCategory { get; set; } = [];

    /// <summary>The 5 locations with the most items.</summary>
    public List<CountRow> TopLocations { get; set; } = [];

    public List<AdminItemRowVm> LatestItems { get; set; } = [];

    /// <summary>Width of a progress bar, relative to all items (0-100).</summary>
    public int Percent(int count) => TotalItems == 0 ? 0 : (int)Math.Round(100.0 * count / TotalItems);
}
