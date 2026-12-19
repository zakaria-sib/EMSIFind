using EmsiFind.Models;
using EmsiFind.ViewModels.Admin;

namespace EmsiFind.Services;

/// <summary>
/// Admin management of the reference lists (categories and locations). Names are unique
/// (case-insensitive); one that is used by items cannot be deleted.
/// </summary>
public interface IReferenceDataService
{
    Task<List<ReferenceRowVm>> GetAllAsync(ReferenceKind kind);
    Task<ServiceResult<ReferenceFormVm>> GetForEditAsync(ReferenceKind kind, int id);
    Task<ServiceResult> CreateAsync(ReferenceKind kind, string name);
    Task<ServiceResult> UpdateAsync(ReferenceKind kind, int id, string name);
    Task<ServiceResult<ReferenceDeleteVm>> GetForDeleteAsync(ReferenceKind kind, int id);
    Task<ServiceResult> DeleteAsync(ReferenceKind kind, int id);
}
