using EmsiFind.ViewModels.Admin;

namespace EmsiFind.Services;

/// <summary>Admin moderation of items. Every method requires isAdmin (checked here too).</summary>
public interface IAdminItemService
{
    /// <summary>All items (every status), filtered by status / type / title, newest first, paged.</summary>
    Task<AdminItemListVm> SearchAsync(AdminItemFilterVm filter);

    /// <summary>The item to show on the delete confirmation page.</summary>
    Task<ServiceResult<AdminItemRowVm>> GetForDeleteAsync(int id, bool isAdmin);

    /// <summary>Deletes the item (its claims are deleted by cascade) and then its photo file.</summary>
    Task<ServiceResult> DeleteAsync(int id, bool isAdmin);
}
