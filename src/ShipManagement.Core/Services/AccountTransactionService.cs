using Microsoft.Extensions.Logging;
using ShipManagement.Core.Abstractions;
using ShipManagement.Core.Models;
using ShipManagement.Core.Requests;
using ShipManagement.Core.Responses;

namespace ShipManagement.Core.Services;

public sealed partial class AccountTransactionService(
    IAccountTransactionRepository transactions,
    ILogger<AccountTransactionService> logger)
{
    public async Task<AccountTransactionResponse> CreateAsync(
        string shipCode, AccountTransactionRequest request, CancellationToken cancellationToken)
    {
        var transaction = await transactions.CreateAsync(shipCode, request.ToInput(), cancellationToken);
        LogCreated(transaction.TransactionId, transaction.ShipCode, transaction.AccountNumber, transaction.Period, transaction.Value);
        return transaction;
    }

    public Task<AccountTransactionResponse> GetByIdAsync(string shipCode, long transactionId, CancellationToken cancellationToken) =>
        transactions.GetByIdAsync(shipCode, transactionId, cancellationToken);

    public Task<PagedResult<AccountTransactionResponse>> ListAsync(
        string shipCode, AccountTransactionListQuery query, CancellationToken cancellationToken)
    {
        var filter = new AccountTransactionListFilter(query.ToPeriodStart(), query.AccountNumber, query.ToReferenceFilter());

        return transactions.ListAsync(shipCode, filter, query.ToPageRequest(), cancellationToken);
    }

    /// <summary>Replaces the account, period and value; the previous version is kept in the history.</summary>
    public async Task<AccountTransactionResponse> UpdateAsync(
        string shipCode, long transactionId, AccountTransactionRequest request, CancellationToken cancellationToken)
    {
        var transaction = await transactions.UpdateAsync(shipCode, transactionId, request.ToInput(), cancellationToken);
        LogCorrected(transaction.TransactionId, transaction.ShipCode, transaction.AccountNumber, transaction.Period, transaction.Value);
        return transaction;
    }

    /// <summary>Deletes one transaction; it is kept in the history.</summary>
    public async Task DeleteAsync(string shipCode, long transactionId, CancellationToken cancellationToken)
    {
        await transactions.DeleteAsync(shipCode, transactionId, cancellationToken);
        LogDeleted(transactionId, shipCode);
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Created transaction {TransactionId} for ship {ShipCode}, account {AccountNumber}, period {Period}: {Value}")]
    private partial void LogCreated(long transactionId, string shipCode, string accountNumber, string period, decimal value);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Corrected transaction {TransactionId} for ship {ShipCode} to account {AccountNumber}, period {Period}: {Value}")]
    private partial void LogCorrected(long transactionId, string shipCode, string accountNumber, string period, decimal value);

    [LoggerMessage(Level = LogLevel.Information, Message = "Deleted transaction {TransactionId} of ship {ShipCode}")]
    private partial void LogDeleted(long transactionId, string shipCode);
}
