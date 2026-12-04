using ShipManagement.Core.Models;

namespace ShipManagement.Core.Abstractions;

public interface IRoleRepository
{
    Task<IReadOnlyList<Role>> ListAsync(CancellationToken cancellationToken);
}

public interface IUserRepository
{
    Task<User> CreateAsync(string fullName, int roleId, CancellationToken cancellationToken);

    Task<User> GetByIdAsync(int userId, CancellationToken cancellationToken);

    Task<PagedResult<User>> ListAsync(PageRequest page, CancellationToken cancellationToken);
}

public interface IShipRepository
{
    Task<Ship> CreateAsync(Ship ship, CancellationToken cancellationToken);

    Task<Ship> GetByCodeAsync(string shipCode, CancellationToken cancellationToken);

    /// <param name="status">Null returns ships of every status.</param>
    Task<PagedResult<Ship>> ListAsync(ShipStatus? status, PageRequest page, CancellationToken cancellationToken);
}

public interface IUserShipRepository
{
    /// <returns>True when the assignment is new, false when it already existed.</returns>
    Task<bool> AssignAsync(int userId, string shipCode, CancellationToken cancellationToken);

    Task UnassignAsync(int userId, string shipCode, CancellationToken cancellationToken);

    /// <param name="status">Null returns assigned ships of every status.</param>
    Task<PagedResult<Ship>> ListByUserAsync(
        int userId, ShipStatus? status, PageRequest page, CancellationToken cancellationToken);
}

public interface ICrewRepository
{
    Task<PagedResult<CrewListItem>> ListByShipAsync(
        string shipCode, CrewListFilter filter, PageRequest page, CancellationToken cancellationToken);
}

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

public interface IAccountTransactionRepository
{
    Task<AccountTransaction> CreateAsync(
        string shipCode, AccountTransactionInput input, CancellationToken cancellationToken);

    Task<AccountTransaction> GetByIdAsync(string shipCode, long transactionId, CancellationToken cancellationToken);

    /// <param name="period">Null lists every period.</param>
    /// <param name="accountNumber">Null lists every account.</param>
    /// <param name="reference">Null lists transactions with any reference or none.</param>
    Task<PagedResult<AccountTransaction>> ListAsync(
        string shipCode,
        DateOnly? period,
        string? accountNumber,
        string? reference,
        PageRequest page,
        CancellationToken cancellationToken);

    /// <summary>Replaces the account, period and value of one transaction.</summary>
    Task<AccountTransaction> UpdateAsync(
        string shipCode, long transactionId, AccountTransactionInput input, CancellationToken cancellationToken);

    Task DeleteAsync(string shipCode, long transactionId, CancellationToken cancellationToken);
}

public interface IFinancialReportRepository
{
    Task<FinancialReport> GetDetailAsync(string shipCode, DateOnly period, CancellationToken cancellationToken);

    Task<FinancialReport> GetSummaryAsync(string shipCode, DateOnly period, CancellationToken cancellationToken);
}
