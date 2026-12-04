using ShipManagement.Core.Models;
using ShipManagement.Core.Responses;

namespace ShipManagement.Core.Abstractions;

public interface IAccountTransactionRepository
{
    Task<AccountTransactionResponse> CreateAsync(
        string shipCode, AccountTransactionInput input, CancellationToken cancellationToken);

    Task<AccountTransactionResponse> GetByIdAsync(string shipCode, long transactionId, CancellationToken cancellationToken);

    Task<PagedResult<AccountTransactionResponse>> ListAsync(
        string shipCode, AccountTransactionListFilter filter, PageRequest page, CancellationToken cancellationToken);

    /// <summary>Replaces the account, period and value of one transaction.</summary>
    Task<AccountTransactionResponse> UpdateAsync(
        string shipCode, long transactionId, AccountTransactionInput input, CancellationToken cancellationToken);

    Task DeleteAsync(string shipCode, long transactionId, CancellationToken cancellationToken);
}
