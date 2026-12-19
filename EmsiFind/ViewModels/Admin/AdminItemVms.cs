using EmsiFind.Models;

namespace EmsiFind.ViewModels.Admin;

/// <summary>Filters of the admin item list (?status=&amp;type=&amp;q=&amp;page=).</summary>
public class AdminItemFilterVm
{
    public ItemStatus? Status { get; set; }
    public ItemType? Type { get; set; }
    /// <summary>Text searched in the title.</summary>
    public string? Q { get; set; }
    public int Page { get; set; } = 1;

    public bool HasFilters => Status is not null || Type is not null || !string.IsNullOrEmpty(Q);

    public void Normalize()
    {
        Q = string.IsNullOrWhiteSpace(Q) ? null : Q.Trim();
        if (Q is { Length: > 100 })
        {
            Q = Q[..100];
        }
        if (Page < 1)
        {
            Page = 1;
        }
    }

    public Dictionary<string, string> ToRouteValues()
    {
        var values = new Dictionary<string, string>();
        if (Status is not null) values["status"] = Status.Value.ToString();
        if (Type is not null) values["type"] = Type.Value.ToString();
        if (Q is not null) values["q"] = Q;
        return values;
    }
}

/// <summary>One item in an admin table (moderation: the poster's full name and email are shown).</summary>
public class AdminItemRowVm
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public ItemType Type { get; set; }
    public ItemStatus Status { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string LocationName { get; set; } = string.Empty;
    public string PosterFullName { get; set; } = string.Empty;
    public string? PosterEmail { get; set; }
    public int ClaimCount { get; set; }
    public string? ImagePath { get; set; }

    /// <summary>UTC, as stored. Display with AppDate.FormatDateTime (Moroccan time).</summary>
    public DateTime CreatedAtUtc { get; set; }
}

/// <summary>Admin item list: all statuses, filters, paging.</summary>
public class AdminItemListVm
{
    public const int PageSize = 20;

    public AdminItemFilterVm Filter { get; set; } = new();
    public List<AdminItemRowVm> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; }

    public PagerVm Pager => new()
    {
        Page = Page,
        TotalPages = TotalPages,
        Area = "Admin",
        Controller = "Items",
        Action = "Index",
        RouteValues = Filter.ToRouteValues()
    };
}
