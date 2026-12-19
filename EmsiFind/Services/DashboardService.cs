using EmsiFind.Data;
using EmsiFind.Models;
using EmsiFind.ViewModels.Admin;
using Microsoft.EntityFrameworkCore;

namespace EmsiFind.Services;

/// <summary>Admin dashboard. Every count is a COUNT / GROUP BY executed by SQL Server.</summary>
public class DashboardService(ApplicationDbContext db) : IDashboardService
{
    private const int TopLocationCount = 5;
    private const int LatestItemCount = 10;

    public async Task<DashboardVm> GetAsync()
    {
        // Items per status: SELECT Status, COUNT(*) ... GROUP BY Status
        var perStatus = await db.Items
            .GroupBy(i => i.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Status, x => x.Count);

        // Students: users having the Student role.
        var studentCount = await db.UserRoles
            .CountAsync(ur => db.Roles.Any(r => r.Id == ur.RoleId && r.Name == AppRoles.Student));

        // Items per category: GROUP BY CategoryId, then every category (also those with 0 items).
        var perCategory = await db.Items
            .GroupBy(i => i.CategoryId)
            .Select(g => new { Id = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Id, x => x.Count);
        var categories = await db.Categories.AsNoTracking()
            .Select(c => new { c.Id, c.Name })
            .ToListAsync();
        var itemsPerCategory = categories
            .Select(c => new CountRow(c.Name, perCategory.GetValueOrDefault(c.Id)))
            .OrderByDescending(r => r.Count)
            .ThenBy(r => r.Name)
            .ToList();

        // Top 5 locations: GROUP BY LocationId, ORDER BY COUNT(*) DESC, TOP(5), with the name.
        var topLocations = await db.Items
            .GroupBy(i => i.LocationId)
            .Select(g => new { Id = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .Take(TopLocationCount)
            .Join(db.Locations, x => x.Id, l => l.Id, (x, l) => new { l.Name, x.Count })
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.Name)
            .ToListAsync();

        var latest = await AdminItemService.ToRows(db.Items.AsNoTracking()
                .OrderByDescending(i => i.CreatedAt)
                .ThenByDescending(i => i.Id)
                .Take(LatestItemCount))
            .ToListAsync();

        return new DashboardVm
        {
            TotalItems = perStatus.Values.Sum(),
            OpenItems = perStatus.GetValueOrDefault(ItemStatus.Open),
            ClaimPendingItems = perStatus.GetValueOrDefault(ItemStatus.ClaimPending),
            ReturnedItems = perStatus.GetValueOrDefault(ItemStatus.Returned),
            ClosedItems = perStatus.GetValueOrDefault(ItemStatus.Closed),
            StudentCount = studentCount,
            ItemsPerCategory = itemsPerCategory,
            TopLocations = topLocations.Select(x => new CountRow(x.Name, x.Count)).ToList(),
            LatestItems = latest
        };
    }
}
