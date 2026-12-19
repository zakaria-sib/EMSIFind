using EmsiFind.Data;
using EmsiFind.Infrastructure;
using EmsiFind.Models;
using EmsiFind.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace EmsiFind.Services;

public class ClaimService(ApplicationDbContext db) : IClaimService
{
    public const string OwnItemMessage = "Vous ne pouvez pas réclamer votre propre objet.";
    public const string UnavailableMessage = "Cet objet n'est plus disponible : il a été restitué ou clôturé.";
    public const string AlreadyPendingMessage = "Vous avez déjà une réclamation en attente pour cet objet.";
    public const string AnswerRequiredMessage = "La réponse à la question de vérification est obligatoire.";
    public const string MessageRequiredMessage = "Le message est obligatoire.";
    public const string AlreadyProcessedMessage = "Cette réclamation a déjà été traitée.";

    private const int MaxMessageLength = 500;
    private const int MaxAnswerLength = 200;

    public async Task<ServiceResult<ClaimCreateVm>> GetCreateFormAsync(int itemId, string userId)
    {
        var item = await db.Items.AsNoTracking()
            .Where(i => i.Id == itemId)
            .Select(i => new
            {
                i.Id,
                i.Title,
                i.Type,
                i.Status,
                i.ImagePath,
                i.UserId,
                i.DateOccurred,
                i.VerificationQuestion, // the question only: the answer is never read here
                CategoryName = i.Category.Name,
                LocationName = i.Location.Name,
                PosterFullName = i.User.FullName
            })
            .FirstOrDefaultAsync();

        if (item is null)
        {
            return ServiceResult<ClaimCreateVm>.NotFound();
        }

        var error = await CheckCanClaimAsync(item.Id, item.UserId, item.Status, userId);
        if (error is not null)
        {
            return ServiceResult<ClaimCreateVm>.Fail(error);
        }

        return ServiceResult<ClaimCreateVm>.Ok(new ClaimCreateVm
        {
            ItemId = item.Id,
            ItemTitle = item.Title,
            ItemType = item.Type,
            ItemImagePath = item.ImagePath,
            CategoryName = item.CategoryName,
            LocationName = item.LocationName,
            DateOccurred = item.DateOccurred,
            PosterFirstName = DisplayText.FirstName(item.PosterFullName),
            VerificationQuestion = item.Type == ItemType.Found ? item.VerificationQuestion : null
        });
    }

    public async Task<ServiceResult<int>> CreateAsync(int itemId, string userId, string message, string? answer)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();

        // Lock the item row until the end of the transaction (a no-op UPDATE takes a row lock
        // on SQL Server and SQLite). Two simultaneous claims on the same item (e.g. a double
        // click) then run one after the other, so the "one pending claim per user" check
        // below always sees the other one.
        var locked = await db.Items
            .Where(i => i.Id == itemId)
            .ExecuteUpdateAsync(s => s.SetProperty(i => i.Status, i => i.Status));
        if (locked == 0)
        {
            return ServiceResult<int>.NotFound();
        }

        var item = await db.Items.AsNoTracking()
            .Where(i => i.Id == itemId)
            .Select(i => new { i.Id, i.UserId, i.Status, i.Type })
            .FirstOrDefaultAsync();
        if (item is null)
        {
            return ServiceResult<int>.NotFound();
        }

        var error = await CheckCanClaimAsync(item.Id, item.UserId, item.Status, userId);
        if (error is not null)
        {
            return ServiceResult<int>.Fail(error);
        }

        message = message?.Trim() ?? string.Empty;
        answer = string.IsNullOrWhiteSpace(answer) ? null : answer.Trim();

        if (message.Length == 0)
        {
            return ServiceResult<int>.Fail(MessageRequiredMessage);
        }
        if (message.Length > MaxMessageLength)
        {
            return ServiceResult<int>.Fail($"Le message ne doit pas dépasser {MaxMessageLength} caractères.");
        }
        if (item.Type == ItemType.Found)
        {
            if (answer is null)
            {
                return ServiceResult<int>.Fail(AnswerRequiredMessage);
            }
            if (answer.Length > MaxAnswerLength)
            {
                return ServiceResult<int>.Fail($"La réponse ne doit pas dépasser {MaxAnswerLength} caractères.");
            }
        }
        else
        {
            answer = null; // no verification question on Lost items
        }

        var claim = new Claim
        {
            ItemId = item.Id,
            ClaimantId = userId,
            Message = message,
            Answer = answer,
            Status = ClaimStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };
        db.Claims.Add(claim);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Safety net behind the row lock: the unique filtered index
            // UX_Claims_ItemId_ClaimantId_Pending refused a second Pending claim.
            // Any other database error is not hidden.
            db.ChangeTracker.Clear();
            var duplicate = await db.Claims.AnyAsync(c =>
                c.ItemId == itemId && c.ClaimantId == userId && c.Status == ClaimStatus.Pending);
            if (duplicate)
            {
                return ServiceResult<int>.Fail(AlreadyPendingMessage); // rollback on dispose
            }
            throw;
        }

        // First claim on an Open item -> ClaimPending. Conditional UPDATEs (not a tracked
        // entity) so that a concurrent Accept/Close is never overwritten: if the item was
        // Returned/Closed meanwhile, the claim is rolled back.
        await db.Items
            .Where(i => i.Id == itemId && i.Status == ItemStatus.Open)
            .ExecuteUpdateAsync(s => s.SetProperty(i => i.Status, ItemStatus.ClaimPending));
        var stillClaimable = await db.Items
            .AnyAsync(i => i.Id == itemId && i.Status == ItemStatus.ClaimPending);
        if (!stillClaimable)
        {
            return ServiceResult<int>.Fail(UnavailableMessage); // disposed without Commit = rollback
        }

        await transaction.CommitAsync();
        return ServiceResult<int>.Ok(claim.Id);
    }

    public async Task<ServiceResult> AcceptAsync(int claimId, string userId)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();

        // Read inside the transaction.
        var claim = await ReadClaimAsync(claimId);
        if (claim is null)
        {
            return ServiceResult.NotFound();
        }
        if (claim.PosterId != userId)
        {
            return ServiceResult.Forbidden(); // poster only, Admin included
        }
        if (claim.Status != ClaimStatus.Pending)
        {
            return ServiceResult.Fail(AlreadyProcessedMessage);
        }
        if (claim.ItemStatus is ItemStatus.Returned or ItemStatus.Closed)
        {
            return ServiceResult.Fail(UnavailableMessage);
        }

        // Each UPDATE re-checks the current status in its WHERE clause: if another request
        // changed it in the meantime, 0 rows are affected and the whole transaction is rolled
        // back (returning without Commit disposes = rolls back).
        var itemUpdated = await db.Items
            .Where(i => i.Id == claim.ItemId &&
                        (i.Status == ItemStatus.Open || i.Status == ItemStatus.ClaimPending))
            .ExecuteUpdateAsync(s => s.SetProperty(i => i.Status, ItemStatus.Returned));
        if (itemUpdated == 0)
        {
            return ServiceResult.Fail(UnavailableMessage);
        }

        var claimUpdated = await db.Claims
            .Where(c => c.Id == claimId && c.Status == ClaimStatus.Pending)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.Status, ClaimStatus.Accepted));
        if (claimUpdated == 0)
        {
            return ServiceResult.Fail(AlreadyProcessedMessage);
        }

        await db.Claims
            .Where(c => c.ItemId == claim.ItemId && c.Id != claimId && c.Status == ClaimStatus.Pending)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.Status, ClaimStatus.Rejected));

        await transaction.CommitAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> RejectAsync(int claimId, string userId)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();

        var claim = await ReadClaimAsync(claimId);
        if (claim is null)
        {
            return ServiceResult.NotFound();
        }
        if (claim.PosterId != userId)
        {
            return ServiceResult.Forbidden();
        }
        if (claim.Status != ClaimStatus.Pending)
        {
            return ServiceResult.Fail(AlreadyProcessedMessage);
        }

        var claimUpdated = await db.Claims
            .Where(c => c.Id == claimId && c.Status == ClaimStatus.Pending)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.Status, ClaimStatus.Rejected));
        if (claimUpdated == 0)
        {
            return ServiceResult.Fail(AlreadyProcessedMessage);
        }

        // Last pending claim rejected -> the item can be claimed again.
        var anyPendingLeft = await db.Claims
            .AnyAsync(c => c.ItemId == claim.ItemId && c.Status == ClaimStatus.Pending);
        if (!anyPendingLeft)
        {
            await db.Items
                .Where(i => i.Id == claim.ItemId && i.Status == ItemStatus.ClaimPending)
                .ExecuteUpdateAsync(s => s.SetProperty(i => i.Status, ItemStatus.Open));
        }

        await transaction.CommitAsync();
        return ServiceResult.Ok();
    }

    public Task<List<MyClaimVm>> GetMineAsync(string userId) =>
        db.Claims.AsNoTracking()
            .Where(c => c.ClaimantId == userId)
            .OrderByDescending(c => c.CreatedAt)
            .ThenByDescending(c => c.Id)
            .Select(c => new MyClaimVm
            {
                Id = c.Id,
                Status = c.Status,
                Message = c.Message,
                Answer = c.Answer,
                CreatedAtUtc = c.CreatedAt,
                ItemId = c.ItemId,
                ItemTitle = c.Item.Title,
                ItemType = c.Item.Type,
                ItemStatus = c.Item.Status,
                ItemImagePath = c.Item.ImagePath,
                // Contact details only once the claim is accepted (decided in SQL).
                PosterFullName = c.Status == ClaimStatus.Accepted ? c.Item.User.FullName : null,
                PosterEmail = c.Status == ClaimStatus.Accepted ? c.Item.User.Email : null
            })
            .ToListAsync();

    // ----- helpers -----

    /// <summary>
    /// The rules that decide whether <paramref name="userId"/> may claim the item.
    /// Returns a French message, or null if the claim is allowed.
    /// </summary>
    private async Task<string?> CheckCanClaimAsync(int itemId, string posterId, ItemStatus status, string userId)
    {
        if (posterId == userId)
        {
            return OwnItemMessage;
        }
        if (status is ItemStatus.Returned or ItemStatus.Closed)
        {
            return UnavailableMessage;
        }
        var alreadyPending = await db.Claims.AnyAsync(c =>
            c.ItemId == itemId && c.ClaimantId == userId && c.Status == ClaimStatus.Pending);
        return alreadyPending ? AlreadyPendingMessage : null;
    }

    private Task<ClaimInfo?> ReadClaimAsync(int claimId) =>
        db.Claims.AsNoTracking()
            .Where(c => c.Id == claimId)
            .Select(c => new ClaimInfo(c.ItemId, c.Status, c.Item.UserId, c.Item.Status))
            .FirstOrDefaultAsync();

    private sealed record ClaimInfo(int ItemId, ClaimStatus Status, string PosterId, ItemStatus ItemStatus);
}
