using EmsiFind.ViewModels.Admin;

namespace EmsiFind.Services;

public interface IDashboardService
{
    /// <summary>Counters, items per category, top 5 locations and the 10 latest items.</summary>
    Task<DashboardVm> GetAsync();
}
