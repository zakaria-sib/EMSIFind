using EmsiFind.Data;
using Microsoft.EntityFrameworkCore;

namespace EmsiFind.Services;

public class LookupService(ApplicationDbContext db) : ILookupService
{
    // "Autre" is always listed last.
    public Task<List<LookupItem>> GetCategoriesAsync() =>
        db.Categories.AsNoTracking()
            .OrderBy(c => c.Name == "Autre").ThenBy(c => c.Name)
            .Select(c => new LookupItem(c.Id, c.Name))
            .ToListAsync();

    public Task<List<LookupItem>> GetLocationsAsync() =>
        db.Locations.AsNoTracking()
            .OrderBy(l => l.Name == "Autre").ThenBy(l => l.Name)
            .Select(l => new LookupItem(l.Id, l.Name))
            .ToListAsync();
}
