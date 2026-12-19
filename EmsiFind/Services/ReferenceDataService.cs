using System.Linq.Expressions;
using EmsiFind.Data;
using EmsiFind.Infrastructure;
using EmsiFind.Models;
using EmsiFind.ViewModels.Admin;
using Microsoft.EntityFrameworkCore;

namespace EmsiFind.Services;

/// <summary>
/// Categories and locations share the same code: each public method picks the table
/// (DbSet) and the Item foreign key that points to it, then calls a generic helper.
/// </summary>
public class ReferenceDataService(ApplicationDbContext db) : IReferenceDataService
{
    private const int MaxNameLength = 50;

    public Task<List<ReferenceRowVm>> GetAllAsync(ReferenceKind kind) => kind switch
    {
        ReferenceKind.Category => GetAllAsync(db.Categories, i => i.CategoryId),
        _ => GetAllAsync(db.Locations, i => i.LocationId)
    };

    public Task<ServiceResult<ReferenceFormVm>> GetForEditAsync(ReferenceKind kind, int id) => kind switch
    {
        ReferenceKind.Category => GetForEditAsync(db.Categories, kind, id),
        _ => GetForEditAsync(db.Locations, kind, id)
    };

    public Task<ServiceResult> CreateAsync(ReferenceKind kind, string name) => kind switch
    {
        ReferenceKind.Category => SaveAsync(db.Categories, kind, 0, name),
        _ => SaveAsync(db.Locations, kind, 0, name)
    };

    public Task<ServiceResult> UpdateAsync(ReferenceKind kind, int id, string name) => kind switch
    {
        ReferenceKind.Category => SaveAsync(db.Categories, kind, id, name),
        _ => SaveAsync(db.Locations, kind, id, name)
    };

    public Task<ServiceResult<ReferenceDeleteVm>> GetForDeleteAsync(ReferenceKind kind, int id) => kind switch
    {
        ReferenceKind.Category => GetForDeleteAsync(db.Categories, i => i.CategoryId, kind, id),
        _ => GetForDeleteAsync(db.Locations, i => i.LocationId, kind, id)
    };

    public Task<ServiceResult> DeleteAsync(ReferenceKind kind, int id) => kind switch
    {
        ReferenceKind.Category => DeleteAsync(db.Categories, i => i.CategoryId, kind, id),
        _ => DeleteAsync(db.Locations, i => i.LocationId, kind, id)
    };

    // ----- generic helpers -----

    private async Task<List<ReferenceRowVm>> GetAllAsync<T>(DbSet<T> set, Expression<Func<Item, int>> foreignKey)
        where T : class, INamedEntity
    {
        // Item counts: one GROUP BY on the foreign key, run in the database.
        var counts = await db.Items
            .GroupBy(foreignKey)
            .Select(g => new { Id = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Id, x => x.Count);

        var rows = await set.AsNoTracking()
            .OrderBy(e => e.Name)
            .Select(e => new ReferenceRowVm { Id = e.Id, Name = e.Name })
            .ToListAsync();

        foreach (var row in rows)
        {
            row.ItemCount = counts.GetValueOrDefault(row.Id);
        }
        return rows;
    }

    private static async Task<ServiceResult<ReferenceFormVm>> GetForEditAsync<T>(DbSet<T> set, ReferenceKind kind, int id)
        where T : class, INamedEntity
    {
        var entity = await set.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
        return entity is null
            ? ServiceResult<ReferenceFormVm>.NotFound()
            : ServiceResult<ReferenceFormVm>.Ok(new ReferenceFormVm { Id = entity.Id, Name = entity.Name, Kind = kind });
    }

    /// <summary>Create (id = 0) or rename (id &gt; 0).</summary>
    private async Task<ServiceResult> SaveAsync<T>(DbSet<T> set, ReferenceKind kind, int id, string name)
        where T : class, INamedEntity, new()
    {
        var text = ReferenceText.For(kind);
        name = name?.Trim() ?? string.Empty;
        if (name.Length == 0)
        {
            return ServiceResult.Fail("Le nom est obligatoire.");
        }
        if (name.Length > MaxNameLength)
        {
            return ServiceResult.Fail($"Le nom ne doit pas dépasser {MaxNameLength} caractères.");
        }

        // The database collation is case-insensitive: "cour" and "Cour" are the same name.
        if (await set.AnyAsync(e => e.Name == name && e.Id != id))
        {
            return ServiceResult.Fail(text.Duplicate);
        }

        if (id == 0)
        {
            set.Add(new T { Name = name });
        }
        else
        {
            var entity = await set.FirstOrDefaultAsync(e => e.Id == id);
            if (entity is null)
            {
                return ServiceResult.NotFound();
            }
            entity.Name = name;
        }

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Unique index hit by a simultaneous request with the same name.
            return ServiceResult.Fail(text.Duplicate);
        }
        return ServiceResult.Ok();
    }

    private async Task<ServiceResult<ReferenceDeleteVm>> GetForDeleteAsync<T>(
        DbSet<T> set, Expression<Func<Item, int>> foreignKey, ReferenceKind kind, int id)
        where T : class, INamedEntity
    {
        var entity = await set.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
        if (entity is null)
        {
            return ServiceResult<ReferenceDeleteVm>.NotFound();
        }
        return ServiceResult<ReferenceDeleteVm>.Ok(new ReferenceDeleteVm
        {
            Id = entity.Id,
            Name = entity.Name,
            Kind = kind,
            ItemCount = await CountItemsAsync(foreignKey, id)
        });
    }

    private async Task<ServiceResult> DeleteAsync<T>(
        DbSet<T> set, Expression<Func<Item, int>> foreignKey, ReferenceKind kind, int id)
        where T : class, INamedEntity
    {
        var text = ReferenceText.For(kind);
        var entity = await set.FirstOrDefaultAsync(e => e.Id == id);
        if (entity is null)
        {
            return ServiceResult.NotFound();
        }

        var itemCount = await CountItemsAsync(foreignKey, id);
        if (itemCount > 0)
        {
            return ServiceResult.Fail(text.InUse(itemCount));
        }

        set.Remove(entity);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // An item was posted with it in the meantime: the Restrict foreign key refused.
            return ServiceResult.Fail(text.InUse(await CountItemsAsync(foreignKey, id)));
        }
        return ServiceResult.Ok();
    }

    private Task<int> CountItemsAsync(Expression<Func<Item, int>> foreignKey, int id) =>
        db.Items.Select(foreignKey).CountAsync(key => key == id);
}
