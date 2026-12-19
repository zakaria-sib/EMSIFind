using EmsiFind.ViewModels;

namespace EmsiFind.Services;

/// <summary>
/// Claims: the core business rules. Rule violations are returned as a ServiceResult with a
/// French message, never thrown. Accept / Reject are reserved to the item's poster (not Admin).
/// </summary>
public interface IClaimService
{
    /// <summary>
    /// Loads the claim form for an item (summary + verification question, never the answer).
    /// Fails if the user may not claim this item (own item, Returned/Closed, already pending).
    /// </summary>
    Task<ServiceResult<ClaimCreateVm>> GetCreateFormAsync(int itemId, string userId);

    /// <summary>
    /// Creates a Pending claim. Rules: not on one's own item; not on a Returned/Closed item;
    /// one Pending claim per user per item; Answer required on Found items.
    /// The first claim on an Open item turns it into ClaimPending. Value = new claim id.
    /// </summary>
    Task<ServiceResult<int>> CreateAsync(int itemId, string userId, string message, string? answer);

    /// <summary>
    /// Poster only. In ONE transaction: claim Accepted, item Returned, every other Pending claim
    /// on the item Rejected. Statuses are re-checked inside the transaction.
    /// </summary>
    Task<ServiceResult> AcceptAsync(int claimId, string userId);

    /// <summary>Poster only. Claim Rejected; if no Pending claim remains, the item goes back to Open.</summary>
    Task<ServiceResult> RejectAsync(int claimId, string userId);

    /// <summary>The user's claims, newest first (poster contact only on Accepted claims).</summary>
    Task<List<MyClaimVm>> GetMineAsync(string userId);
}
