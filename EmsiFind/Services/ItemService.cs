using EmsiFind.Data;
using EmsiFind.Infrastructure;
using EmsiFind.Models;
using EmsiFind.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace EmsiFind.Services;

public class ItemService(ApplicationDbContext db, IImageStorageService images) : IItemService
{
    public async Task<ServiceResult<int>> CreateAsync(ItemFormVm form, string userId)
    {
        if (form.Type is not { } type)
        {
            return ServiceResult<int>.Fail("Indiquez si l'objet est perdu ou trouvé.");
        }

        var error = await CheckRulesAsync(form, type);
        if (error is not null)
        {
            return ServiceResult<int>.Fail(error);
        }

        string? imagePath = null;
        if (form.Photo is not null)
        {
            var saved = await images.SaveAsync(form.Photo);
            if (!saved.Succeeded)
            {
                return ServiceResult<int>.Fail(saved.Message!);
            }
            imagePath = saved.Value;
        }

        var item = new Item
        {
            Type = type,
            Status = ItemStatus.Open,
            CreatedAt = DateTime.UtcNow,
            UserId = userId,
            ImagePath = imagePath
        };
        CopyFormToItem(form, item);
        db.Items.Add(item);

        try
        {
            await db.SaveChangesAsync();
        }
        catch
        {
            images.Delete(imagePath); // do not leave an orphan file
            throw;
        }

        return ServiceResult<int>.Ok(item.Id);
    }

    public async Task<ServiceResult<ItemFormVm>> GetForEditAsync(int id, string userId, bool isAdmin)
    {
        var item = await db.Items.AsNoTracking().FirstOrDefaultAsync(i => i.Id == id);
        if (item is null)
        {
            return ServiceResult<ItemFormVm>.NotFound();
        }
        if (!CanManage(item, userId, isAdmin))
        {
            return ServiceResult<ItemFormVm>.Forbidden();
        }
        if (IsFinished(item))
        {
            return ServiceResult<ItemFormVm>.Fail(FinishedMessage);
        }

        return ServiceResult<ItemFormVm>.Ok(new ItemFormVm
        {
            Id = item.Id,
            Title = item.Title,
            Description = item.Description,
            Type = item.Type,
            CategoryId = item.CategoryId,
            LocationId = item.LocationId,
            DateOccurred = item.DateOccurred,
            VerificationQuestion = item.VerificationQuestion,
            // The expected answer is shown to the poster only, never to an admin editing the item.
            VerificationAnswer = item.UserId == userId ? item.VerificationAnswer : null,
            CanSeeAnswer = item.UserId == userId,
            ExistingImagePath = item.ImagePath
        });
    }

    public async Task<ServiceResult> UpdateAsync(int id, ItemFormVm form, string userId, bool isAdmin)
    {
        var item = await db.Items.FirstOrDefaultAsync(i => i.Id == id);
        if (item is null)
        {
            return ServiceResult.NotFound();
        }
        if (!CanManage(item, userId, isAdmin))
        {
            return ServiceResult.Forbidden();
        }
        if (IsFinished(item))
        {
            return ServiceResult.Fail(FinishedMessage);
        }
        if (form.Type is not null && form.Type != item.Type)
        {
            return ServiceResult.Fail("Le type (perdu / trouvé) ne peut pas être modifié après la publication.");
        }

        // Expected answer: only the poster can change it (an admin never sees it), and on Edit an
        // empty field keeps the current answer.
        if (item.Type == ItemType.Found &&
            (item.UserId != userId || string.IsNullOrWhiteSpace(form.VerificationAnswer)))
        {
            form.VerificationAnswer = item.VerificationAnswer;
        }

        // Rules are checked against the stored type, never the posted one.
        var error = await CheckRulesAsync(form, item.Type);
        if (error is not null)
        {
            return ServiceResult.Fail(error);
        }

        var oldImagePath = item.ImagePath;
        string? newImagePath = null;
        if (form.Photo is not null)
        {
            var saved = await images.SaveAsync(form.Photo);
            if (!saved.Succeeded)
            {
                return ServiceResult.Fail(saved.Message!);
            }
            newImagePath = saved.Value;
            item.ImagePath = newImagePath;
        }

        CopyFormToItem(form, item);

        try
        {
            await db.SaveChangesAsync();
        }
        catch
        {
            images.Delete(newImagePath);
            throw;
        }

        // The old photo is deleted only once the new one is safely saved in the database.
        if (newImagePath is not null)
        {
            images.Delete(oldImagePath);
        }
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> CloseAsync(int id, string userId, bool isAdmin)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();

        var item = await db.Items.AsNoTracking().FirstOrDefaultAsync(i => i.Id == id);
        if (item is null)
        {
            return ServiceResult.NotFound();
        }
        if (!CanManage(item, userId, isAdmin))
        {
            return ServiceResult.Forbidden();
        }
        if (item.Status == ItemStatus.Returned)
        {
            return ServiceResult.Fail(ReturnedCannotCloseMessage);
        }
        if (item.Status == ItemStatus.Closed)
        {
            return ServiceResult.Fail("Cet objet est déjà clôturé.");
        }

        // Conditional UPDATE: re-checks the status at write time, so a claim accepted in the
        // meantime (item Returned) is never overwritten by "Closed".
        var updated = await db.Items
            .Where(i => i.Id == id && (i.Status == ItemStatus.Open || i.Status == ItemStatus.ClaimPending))
            .ExecuteUpdateAsync(s => s.SetProperty(i => i.Status, ItemStatus.Closed));
        if (updated == 0)
        {
            return ServiceResult.Fail(ReturnedCannotCloseMessage);
        }

        // Every pending claim on a closed item is rejected, in the same transaction.
        await db.Claims
            .Where(c => c.ItemId == id && c.Status == ClaimStatus.Pending)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.Status, ClaimStatus.Rejected));

        await transaction.CommitAsync();
        return ServiceResult.Ok();
    }

    public async Task<List<MyItemVm>> GetMineAsync(string userId)
    {
        await AutoCloseExpiredAsync();

        // The poster's own page: the expected answer may be shown here.
        var items = await db.Items.AsNoTracking()
            .Where(i => i.UserId == userId)
            .OrderByDescending(i => i.CreatedAt)
            .ThenByDescending(i => i.Id)
            .Select(i => new MyItemVm
            {
                Id = i.Id,
                Title = i.Title,
                Type = i.Type,
                Status = i.Status,
                CategoryName = i.Category.Name,
                LocationName = i.Location.Name,
                DateOccurred = i.DateOccurred,
                ImagePath = i.ImagePath,
                CreatedAtUtc = i.CreatedAt,
                VerificationQuestion = i.VerificationQuestion,
                VerificationAnswer = i.VerificationAnswer,
                Claims = i.Claims
                    .OrderBy(c => c.Status == ClaimStatus.Pending ? 0 : 1)
                    .ThenBy(c => c.CreatedAt)
                    .Select(c => new ItemClaimVm
                    {
                        Id = c.Id,
                        Status = c.Status,
                        ClaimantFullName = c.Claimant.FullName,
                        // Email only once accepted, so both sides can meet.
                        ClaimantEmail = c.Status == ClaimStatus.Accepted ? c.Claimant.Email : null,
                        Message = c.Message,
                        Answer = c.Answer,
                        CreatedAtUtc = c.CreatedAt
                    })
                    .ToList()
            })
            .AsSplitQuery()
            .ToListAsync();

        // Match indicator (computed in C#: accent removal is not a SQL feature).
        foreach (var item in items.Where(i => i.Type == ItemType.Found))
        {
            foreach (var claim in item.Claims)
            {
                claim.AnswerMatches = AnswerMatcher.Matches(item.VerificationAnswer, claim.Answer);
            }
        }
        return items;
    }

    public async Task<ItemListVm> SearchAsync(ItemFilterVm filter)
    {
        filter.Normalize();
        await AutoCloseExpiredAsync();

        // Everything below builds ONE SQL query (IQueryable); nothing is filtered in memory.
        var query = VisibleItems();

        if (filter.Q is { } text)
        {
            // Accent- and case-insensitive: "cles" finds "Clés". EF parameterizes the value
            // and escapes LIKE wildcards, so user input never becomes SQL.
            query = query.Where(i =>
                EF.Functions.Collate(i.Title, AccentInsensitiveCollation).Contains(text) ||
                EF.Functions.Collate(i.Description, AccentInsensitiveCollation).Contains(text));
        }
        if (filter.Type is { } type)
        {
            query = query.Where(i => i.Type == type);
        }
        if (filter.CategoryId is { } categoryId)
        {
            query = query.Where(i => i.CategoryId == categoryId);
        }
        if (filter.LocationId is { } locationId)
        {
            query = query.Where(i => i.LocationId == locationId);
        }
        if (filter.From is { } from)
        {
            query = query.Where(i => i.DateOccurred >= from);
        }
        if (filter.To is { } to)
        {
            query = query.Where(i => i.DateOccurred <= to);
        }

        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)ItemListVm.PageSize));
        var page = Math.Min(filter.Page, totalPages);
        filter.Page = page;

        var items = await ToCards(query
                .OrderByDescending(i => i.CreatedAt)
                .ThenByDescending(i => i.Id)
                .Skip((page - 1) * ItemListVm.PageSize)
                .Take(ItemListVm.PageSize))
            .ToListAsync();

        return new ItemListVm
        {
            Filter = filter,
            Items = items,
            TotalCount = total,
            Page = page,
            TotalPages = totalPages
        };
    }

    public async Task<ServiceResult<ItemDetailsVm>> GetDetailsAsync(int id, string userId, bool isAdmin)
    {
        var item = await db.Items.AsNoTracking()
            .Where(i => i.Id == id)
            .Select(i => new
            {
                i.Id,
                i.Title,
                i.Description,
                i.Type,
                i.Status,
                CategoryName = i.Category.Name,
                LocationName = i.Location.Name,
                i.DateOccurred,
                i.ImagePath,
                i.CreatedAt,
                i.UserId,
                i.CategoryId,
                i.LocationId,
                PosterFullName = i.User.FullName,
                HasPendingClaim = i.Claims.Any(c => c.ClaimantId == userId && c.Status == ClaimStatus.Pending)
                // VerificationQuestion / VerificationAnswer are deliberately not read.
            })
            .FirstOrDefaultAsync();

        if (item is null)
        {
            return ServiceResult<ItemDetailsVm>.NotFound();
        }

        var isOwner = item.UserId == userId;
        var isActive = item.Status is ItemStatus.Open or ItemStatus.ClaimPending;
        List<ItemCardVm> suggestions = item.Type == ItemType.Lost && isActive
            ? await GetSuggestedMatchesAsync(item.CategoryId, item.LocationId, item.DateOccurred)
            : [];

        return ServiceResult<ItemDetailsVm>.Ok(new ItemDetailsVm
        {
            Id = item.Id,
            Title = item.Title,
            Description = item.Description,
            Type = item.Type,
            Status = item.Status,
            CategoryName = item.CategoryName,
            LocationName = item.LocationName,
            DateOccurred = item.DateOccurred,
            ImagePath = item.ImagePath,
            CreatedAtUtc = item.CreatedAt,
            PosterFirstName = DisplayText.FirstName(item.PosterFullName),
            IsOwner = isOwner,
            CanManage = isActive && (isOwner || isAdmin),
            HasPendingClaim = item.HasPendingClaim,
            CanClaim = isActive && !isOwner && !item.HasPendingClaim,
            SuggestedMatches = suggestions
        });
    }

    public async Task<HomeVm> GetHomeAsync(int latestCount)
    {
        await AutoCloseExpiredAsync();

        var latest = await ToCards(VisibleItems()
                .OrderByDescending(i => i.CreatedAt)
                .ThenByDescending(i => i.Id)
                .Take(latestCount))
            .ToListAsync();

        return new HomeVm
        {
            LatestItems = latest,
            OpenCount = await VisibleItems().CountAsync(),
            ReturnedCount = await db.Items.CountAsync(i => i.Status == ItemStatus.Returned)
        };
    }

    public async Task<int> AutoCloseExpiredAsync()
    {
        // One UPDATE in SQL. Only Open items: a ClaimPending item waits for its poster's decision.
        // The condition is re-checked by SQL Server on each row, so an item that just became
        // ClaimPending (claim created at the same moment) is not closed.
        var limit = DateTime.UtcNow.AddDays(-AutoCloseAfterDays);
        return await db.Items
            .Where(i => i.Status == ItemStatus.Open && i.CreatedAt < limit)
            .ExecuteUpdateAsync(s => s.SetProperty(i => i.Status, ItemStatus.Closed));
    }

    // ----- helpers -----

    /// <summary>Open items older than this (counted from CreatedAt) are closed automatically.</summary>
    public const int AutoCloseAfterDays = 30;

    /// <summary>SQL Server collation used for the text search (case- and accent-insensitive).</summary>
    private const string AccentInsensitiveCollation = "Latin1_General_CI_AI";

    /// <summary>Items shown to everyone: Open and ClaimPending (read-only query).</summary>
    private IQueryable<Item> VisibleItems() =>
        db.Items.AsNoTracking()
            .Where(i => i.Status == ItemStatus.Open || i.Status == ItemStatus.ClaimPending);

    /// <summary>Projection to cards, done in SQL (only the needed columns are read).</summary>
    private static IQueryable<ItemCardVm> ToCards(IQueryable<Item> query) =>
        query.Select(i => new ItemCardVm
        {
            Id = i.Id,
            Title = i.Title,
            Type = i.Type,
            Status = i.Status,
            CategoryName = i.Category.Name,
            LocationName = i.Location.Name,
            DateOccurred = i.DateOccurred,
            ImagePath = i.ImagePath,
            CreatedAtUtc = i.CreatedAt
        });

    /// <summary>
    /// Up to 4 visible (Open or ClaimPending, same rule as Parcourir) Found items with the same
    /// category AND location, found within 7 days (before or after) of the lost date, newest first.
    /// ClaimPending is included: a pending claim may come from the wrong person, and the real
    /// owner must still see the item. Computed in SQL.
    /// </summary>
    private Task<List<ItemCardVm>> GetSuggestedMatchesAsync(int categoryId, int locationId, DateOnly lostDate)
    {
        var from = lostDate.AddDays(-MatchWindowDays);
        var to = lostDate.AddDays(MatchWindowDays);
        return ToCards(VisibleItems()
                .Where(i => i.Type == ItemType.Found &&
                            i.CategoryId == categoryId &&
                            i.LocationId == locationId &&
                            i.DateOccurred >= from &&
                            i.DateOccurred <= to)
                .OrderByDescending(i => i.CreatedAt)
                .ThenByDescending(i => i.Id)
                .Take(MaxSuggestedMatches))
            .ToListAsync();
    }

    private const string FinishedMessage = "Un objet restitué ou clôturé ne peut plus être modifié.";
    private const string ReturnedCannotCloseMessage = "Cet objet a déjà été restitué : il ne peut pas être clôturé.";

    /// <summary>Suggested matches: Found items within this many days of the lost date.</summary>
    private const int MatchWindowDays = 7;
    private const int MaxSuggestedMatches = 4;

    private static bool CanManage(Item item, string userId, bool isAdmin) => isAdmin || item.UserId == userId;

    private static bool IsFinished(Item item) => item.Status is ItemStatus.Returned or ItemStatus.Closed;

    /// <summary>
    /// Business rules shared by Create and Update (also checked by the form, but the service is
    /// the authority). Returns a French error message, or null when everything is valid.
    /// </summary>
    private async Task<string?> CheckRulesAsync(ItemFormVm form, ItemType type)
    {
        if (form.CategoryId is not { } categoryId || !await db.Categories.AnyAsync(c => c.Id == categoryId))
        {
            return "La catégorie choisie n'existe pas.";
        }
        if (form.LocationId is not { } locationId || !await db.Locations.AnyAsync(l => l.Id == locationId))
        {
            return "Le lieu choisi n'existe pas.";
        }
        if (form.DateOccurred is not { } date)
        {
            return "La date est obligatoire.";
        }
        if (date > AppDate.Today())
        {
            return "La date ne peut pas être dans le futur.";
        }
        if (type == ItemType.Found &&
            (string.IsNullOrWhiteSpace(form.VerificationQuestion) || string.IsNullOrWhiteSpace(form.VerificationAnswer)))
        {
            return "La question de vérification et la réponse attendue sont obligatoires pour un objet trouvé.";
        }
        return null;
    }

    /// <summary>Copies the editable fields (not Type, Status, owner or photo).</summary>
    private static void CopyFormToItem(ItemFormVm form, Item item)
    {
        item.Title = form.Title.Trim();
        item.Description = form.Description.Trim();
        item.CategoryId = form.CategoryId!.Value;
        item.LocationId = form.LocationId!.Value;
        item.DateOccurred = form.DateOccurred!.Value;

        // The verification question only exists on Found items; it is dropped for Lost items.
        if (item.Type == ItemType.Found)
        {
            item.VerificationQuestion = form.VerificationQuestion?.Trim();
            item.VerificationAnswer = form.VerificationAnswer?.Trim();
        }
        else
        {
            item.VerificationQuestion = null;
            item.VerificationAnswer = null;
        }
    }
}
