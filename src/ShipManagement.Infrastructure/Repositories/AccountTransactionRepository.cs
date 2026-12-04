using ShipManagement.Core.Abstractions;
using ShipManagement.Core.Models;
using ShipManagement.Core.Responses;
using ShipManagement.Core.Validation;
using ShipManagement.Infrastructure.Data;

namespace ShipManagement.Infrastructure.Repositories;

public sealed class AccountTransactionRepository(StoredProcedureExecutor database) : IAccountTransactionRepository
{
    public async Task<AccountTransactionResponse> CreateAsync(
        string shipCode, AccountTransactionInput input, CancellationToken cancellationToken) =>
        ToResponse(await database.QuerySingleAsync<TransactionRow>(
            StoredProcedures.AccountTransaction.Create,
            new
            {
                ShipCode = shipCode,
                input.AccountNumber,
                AccountPeriod = input.Period,
                ActualValue = input.Value,
                input.Reference,
                input.Description,
            },
            cancellationToken));

    public async Task<AccountTransactionResponse> GetByIdAsync(
        string shipCode, long transactionId, CancellationToken cancellationToken) =>
        ToResponse(await database.QuerySingleAsync<TransactionRow>(
            StoredProcedures.AccountTransaction.GetById,
            new { ShipCode = shipCode, TransactionId = transactionId },
            cancellationToken));

    public async Task<PagedResult<AccountTransactionResponse>> ListAsync(
        string shipCode, AccountTransactionListFilter filter, PageRequest page, CancellationToken cancellationToken)
    {
        var rows = await database.QueryPageAsync<TransactionRow>(
            StoredProcedures.AccountTransaction.List,
            new { ShipCode = shipCode, AccountPeriod = filter.Period, filter.AccountNumber, filter.Reference },
            page,
            cancellationToken);

        return rows.Map(ToResponse);
    }

    public async Task<AccountTransactionResponse> UpdateAsync(
        string shipCode, long transactionId, AccountTransactionInput input, CancellationToken cancellationToken) =>
        ToResponse(await database.QuerySingleAsync<TransactionRow>(
            StoredProcedures.AccountTransaction.Update,
            new
            {
                ShipCode = shipCode,
                TransactionId = transactionId,
                input.AccountNumber,
                AccountPeriod = input.Period,
                ActualValue = input.Value,
                input.Reference,
                input.Description,
            },
            cancellationToken));

    public Task DeleteAsync(string shipCode, long transactionId, CancellationToken cancellationToken) =>
        database.ExecuteAsync(
            StoredProcedures.AccountTransaction.Delete,
            new { ShipCode = shipCode, TransactionId = transactionId },
            cancellationToken);

    private static AccountTransactionResponse ToResponse(TransactionRow row) => new()
    {
        TransactionId = row.TransactionId,
        ShipCode = row.ShipCode,
        AccountNumber = row.AccountNumber,
        Period = AccountPeriod.ToText(row.AccountPeriod),
        Value = row.ActualValue,
        Reference = row.Reference,
        Description = row.Description,
    };

    private sealed class TransactionRow
    {
        public required long TransactionId { get; init; }

        public required string ShipCode { get; init; }

        public required string AccountNumber { get; init; }

        public required DateOnly AccountPeriod { get; init; }

        public required decimal ActualValue { get; init; }

        public string? Reference { get; init; }

        public string? Description { get; init; }
    }
}
