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
            VerificationAnswer = item.VerificationAnswer,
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

        var item = await db.Items.FirstOrDefaultAsync(i => i.Id == id);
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
            return ServiceResult.Fail("Cet objet a déjà été restitué : il ne peut pas être clôturé.");
        }
        if (item.Status == ItemStatus.Closed)
        {
            return ServiceResult.Fail("Cet objet est déjà clôturé.");
        }

        item.Status = ItemStatus.Closed;
        await db.SaveChangesAsync();

        // Every pending claim on a closed item is rejected, in the same transaction.
        await db.Claims
            .Where(c => c.ItemId == id && c.Status == ClaimStatus.Pending)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.Status, ClaimStatus.Rejected));

        await transaction.CommitAsync();
        return ServiceResult.Ok();
    }

    public Task<List<MyItemVm>> GetMineAsync(string userId) =>
        db.Items.AsNoTracking()
            .Where(i => i.UserId == userId)
            .OrderByDescending(i => i.CreatedAt)
            .Select(i => new MyItemVm
            {
                Id = i.Id,
                Title = i.Title,
                Type = i.Type,
                Status = i.Status,
                CategoryName = i.Category.Name,
                LocationName = i.Location.Name,
                DateOccurred = i.DateOccurred,
                ImagePath = i.ImagePath
            })
            .ToListAsync();

    // ----- helpers -----

    private const string FinishedMessage = "Un objet restitué ou clôturé ne peut plus être modifié.";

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
