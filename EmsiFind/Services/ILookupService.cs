namespace EmsiFind.Services;

/// <summary>An (Id, Name) pair for dropdowns.</summary>
public record LookupItem(int Id, string Name);

/// <summary>Read-only lists of categories and locations, sorted by name.</summary>
public interface ILookupService
{
    Task<List<LookupItem>> GetCategoriesAsync();
    Task<List<LookupItem>> GetLocationsAsync();
}
