namespace EmsiFind.ViewModels;

/// <summary>Data for the shared _Pager partial. Links keep the given route values (filters).</summary>
public class PagerVm
{
    public int Page { get; set; }
    public int TotalPages { get; set; }
    public string Action { get; set; } = "Index";
    public string? Controller { get; set; }
    public string Area { get; set; } = string.Empty;
    public Dictionary<string, string> RouteValues { get; set; } = new();

    /// <summary>Route values for one page number: the filters plus "page".</summary>
    public Dictionary<string, string> For(int page) =>
        new(RouteValues) { ["page"] = page.ToString(), ["area"] = Area };
}
