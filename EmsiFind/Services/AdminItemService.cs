using EmsiFind.Data;
using EmsiFind.Models;
using EmsiFind.ViewModels.Admin;
using Microsoft.EntityFrameworkCore;

namespace EmsiFind.Services;

public class AdminItemService(ApplicationDbContext db, IImageStorageService images) : IAdminItemService
{
    public async Task<AdminItemListVm> SearchAsync(AdminItemFilterVm filter)
    {
        filter.Normalize();

        // One SQL query: filters, count, then one page.
        var query = db.Items.AsNoTracking();
        if (filter.Status is { } status)
        {
            query = query.Where(i => i.Status == status);
        }
        if (filter.Type is { } type)
        {
            query = query.Where(i => i.Type == type);
        }
        if (filter.Q is { } text)
        {
            query = query.Where(i => i.Title.Contains(text));
        }

        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)AdminItemListVm.PageSize));
        var page = Math.Min(filter.Page, totalPages);
        filter.Page = page;

        var items = await ToRows(query
                .OrderByDescending(i => i.CreatedAt)
                .ThenByDescending(i => i.Id)
                .Skip((page - 1) * AdminItemListVm.PageSize)
                .Take(AdminItemListVm.PageSize))
            .ToListAsync();

        return new AdminItemListVm
        {
            Filter = filter,
            Items = items,
            TotalCount = total,
            Page = page,
            TotalPages = totalPages
        };
    }

    public async Task<ServiceResult<AdminItemRowVm>> GetForDeleteAsync(int id, bool isAdmin)
    {
        if (!isAdmin)
        {
            return ServiceResult<AdminItemRowVm>.Forbidden();
        }
        var row = await ToRows(db.Items.AsNoTracking().Where(i => i.Id == id)).FirstOrDefaultAsync();
        return row is null ? ServiceResult<AdminItemRowVm>.NotFound() : ServiceResult<AdminItemRowVm>.Ok(row);
    }

    public async Task<ServiceResult> DeleteAsync(int id, bool isAdmin)
    {
        if (!isAdmin)
        {
            return ServiceResult.Forbidden();
        }

        var item = await db.Items.FirstOrDefaultAsync(i => i.Id == id);
        if (item is null)
        {
            return ServiceResult.NotFound();
        }

        var imagePath = item.ImagePath;
        db.Items.Remove(item); // claims: ON DELETE CASCADE in the database
        await db.SaveChangesAsync();

        // The file is removed only once the row is gone (a failed delete keeps the photo).
        images.Delete(imagePath);
        return ServiceResult.Ok();
    }

    /// <summary>Projection to admin rows, done in SQL.</summary>
    internal static IQueryable<AdminItemRowVm> ToRows(IQueryable<Item> query) =>
        query.Select(i => new AdminItemRowVm
        {
            Id = i.Id,
            Title = i.Title,
            Type = i.Type,
            Status = i.Status,
            CategoryName = i.Category.Name,
            LocationName = i.Location.Name,
            PosterFullName = i.User.FullName,
            PosterEmail = i.User.Email,
            ClaimCount = i.Claims.Count,
            ImagePath = i.ImagePath,
            CreatedAtUtc = i.CreatedAt
        });
}
