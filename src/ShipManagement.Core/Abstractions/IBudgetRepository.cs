using ShipManagement.Core.Models;

namespace ShipManagement.Core.Abstractions;

public interface IBudgetRepository
{
    /// <summary>Creates the budget, or replaces the value of the existing one.</summary>
    Task<BudgetSetResult> SetAsync(
        string shipCode, string accountNumber, DateOnly period, decimal value, CancellationToken cancellationToken);

    Task<Budget> GetAsync(string shipCode, string accountNumber, DateOnly period, CancellationToken cancellationToken);

    /// <param name="period">Null lists every period.</param>
    /// <param name="accountNumber">Null lists every account.</param>
    Task<PagedResult<Budget>> ListAsync(
        string shipCode, DateOnly? period, string? accountNumber, PageRequest page, CancellationToken cancellationToken);

    /// <summary>Removes the budget, so it is missing rather than zero.</summary>
    Task DeleteAsync(string shipCode, string accountNumber, DateOnly period, CancellationToken cancellationToken);
}
