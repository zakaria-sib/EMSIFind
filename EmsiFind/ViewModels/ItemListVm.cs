using Microsoft.AspNetCore.Mvc.Rendering;

namespace EmsiFind.ViewModels;

/// <summary>"Parcourir" page: filters, one page of cards, paging.</summary>
public class ItemListVm
{
    public const int PageSize = 12;

    public ItemFilterVm Filter { get; set; } = new();
    public List<ItemCardVm> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; }

    public IEnumerable<SelectListItem> Categories { get; set; } = [];
    public IEnumerable<SelectListItem> Locations { get; set; } = [];

    public PagerVm Pager => new()
    {
        Page = Page,
        TotalPages = TotalPages,
        Action = "Index",
        Controller = "Items",
        RouteValues = Filter.ToRouteValues()
    };
}
