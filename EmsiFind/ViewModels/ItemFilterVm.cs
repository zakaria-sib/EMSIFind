using EmsiFind.Infrastructure;
using EmsiFind.Models;

namespace EmsiFind.ViewModels;

/// <summary>
/// Search filters of "Parcourir", bound from the query string
/// (?q=&amp;type=&amp;categoryId=&amp;locationId=&amp;from=&amp;to=&amp;page=).
/// </summary>
public class ItemFilterVm
{
    public const int MaxQueryLength = 100;

    /// <summary>Text searched in the title and the description.</summary>
    public string? Q { get; set; }
    public ItemType? Type { get; set; }
    public int? CategoryId { get; set; }
    public int? LocationId { get; set; }
    /// <summary>DateOccurred from (inclusive).</summary>
    public DateOnly? From { get; set; }
    /// <summary>DateOccurred to (inclusive).</summary>
    public DateOnly? To { get; set; }
    public int Page { get; set; } = 1;

    public bool HasFilters =>
        !string.IsNullOrEmpty(Q) || Type is not null || CategoryId is not null ||
        LocationId is not null || From is not null || To is not null;

    /// <summary>Cleans user input: trims the text, swaps reversed dates, page at least 1.</summary>
    public void Normalize()
    {
        Q = string.IsNullOrWhiteSpace(Q) ? null : Q.Trim();
        if (Q is { Length: > MaxQueryLength })
        {
            Q = Q[..MaxQueryLength];
        }
        if (From is { } from && To is { } to && from > to)
        {
            (From, To) = (to, from);
        }
        if (Page < 1)
        {
            Page = 1;
        }
    }

    /// <summary>The filters as query-string values (without page), to keep them when paging.</summary>
    public Dictionary<string, string> ToRouteValues()
    {
        var values = new Dictionary<string, string>();
        if (Q is not null) values["q"] = Q;
        if (Type is not null) values["type"] = Type.Value.ToString();
        if (CategoryId is not null) values["categoryId"] = CategoryId.Value.ToString();
        if (LocationId is not null) values["locationId"] = LocationId.Value.ToString();
        if (From is not null) values["from"] = From.Value.ToString("yyyy-MM-dd");
        if (To is not null) values["to"] = To.Value.ToString("yyyy-MM-dd");
        return values;
    }

    /// <summary>Upper bound for the date inputs.</summary>
    public static string TodayIso => AppDate.Today().ToString("yyyy-MM-dd");
}
