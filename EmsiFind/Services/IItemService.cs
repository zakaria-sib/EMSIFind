using EmsiFind.ViewModels;

namespace EmsiFind.Services;

/// <summary>
/// Business rules for posting items. Ownership: the poster, or an Admin, may edit and close.
/// </summary>
public interface IItemService
{
    /// <summary>Creates an Open item for <paramref name="userId"/>. Value = new item id.</summary>
    Task<ServiceResult<int>> CreateAsync(ItemFormVm form, string userId);

    /// <summary>
    /// Loads an item into the edit form. NotFound / Forbidden, or a Rule failure
    /// if the item is Returned or Closed.
    /// </summary>
    Task<ServiceResult<ItemFormVm>> GetForEditAsync(int id, string userId, bool isAdmin);

    /// <summary>
    /// Updates an item. The Type cannot change; a Returned or Closed item cannot be edited;
    /// a new photo replaces (and deletes) the old one.
    /// </summary>
    Task<ServiceResult> UpdateAsync(int id, ItemFormVm form, string userId, bool isAdmin);

    /// <summary>Closes an item and rejects its pending claims, in one transaction.</summary>
    Task<ServiceResult> CloseAsync(int id, string userId, bool isAdmin);

    /// <summary>The user's own items, newest first.</summary>
    Task<List<MyItemVm>> GetMineAsync(string userId);
}
