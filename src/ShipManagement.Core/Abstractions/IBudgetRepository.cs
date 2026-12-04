using ShipManagement.Core.Models;
using ShipManagement.Core.Responses;

namespace ShipManagement.Core.Abstractions;

public interface IBudgetRepository
{
    /// <summary>Creates the budget, or replaces the value of the existing one.</summary>
    Task<BudgetSetResult> SetAsync(BudgetKey key, decimal value, CancellationToken cancellationToken);

    Task<BudgetResponse> GetAsync(BudgetKey key, CancellationToken cancellationToken);

    Task<PagedResult<BudgetResponse>> ListAsync(
        string shipCode, BudgetListFilter filter, PageRequest page, CancellationToken cancellationToken);

    /// <summary>Removes the budget, so it is missing rather than zero.</summary>
    Task DeleteAsync(BudgetKey key, CancellationToken cancellationToken);
}
