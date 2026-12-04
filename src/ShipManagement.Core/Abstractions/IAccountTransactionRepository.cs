using ShipManagement.Core.Models;

namespace ShipManagement.Core.Abstractions;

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
