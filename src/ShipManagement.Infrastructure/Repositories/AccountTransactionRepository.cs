using ShipManagement.Core.Abstractions;
using ShipManagement.Core.Models;
using ShipManagement.Core.Validation;
using ShipManagement.Infrastructure.Data;

namespace ShipManagement.Infrastructure.Repositories;

public sealed class AccountTransactionRepository(StoredProcedureExecutor database) : IAccountTransactionRepository
{
    public async Task<AccountTransaction> CreateAsync(
        string shipCode, AccountTransactionInput input, CancellationToken cancellationToken) =>
        ToModel(await database.QuerySingleAsync<TransactionRow>(
            "api.AccountTransaction_Create",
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

    public async Task<AccountTransaction> GetByIdAsync(
        string shipCode, long transactionId, CancellationToken cancellationToken) =>
        ToModel(await database.QuerySingleAsync<TransactionRow>(
            "api.AccountTransaction_GetById",
            new { ShipCode = shipCode, TransactionId = transactionId },
            cancellationToken));

    public async Task<PagedResult<AccountTransaction>> ListAsync(
        string shipCode,
        DateOnly? period,
        string? accountNumber,
        string? reference,
        PageRequest page,
        CancellationToken cancellationToken)
    {
        var rows = await database.QueryPageAsync<TransactionRow>(
            "api.AccountTransaction_List",
            new { ShipCode = shipCode, AccountPeriod = period, AccountNumber = accountNumber, Reference = reference },
            page,
            cancellationToken);

        return new PagedResult<AccountTransaction>(
            [.. rows.Items.Select(ToModel)], rows.PageNumber, rows.PageSize, rows.TotalCount);
    }

    public async Task<AccountTransaction> UpdateAsync(
        string shipCode, long transactionId, AccountTransactionInput input, CancellationToken cancellationToken) =>
        ToModel(await database.QuerySingleAsync<TransactionRow>(
            "api.AccountTransaction_Update",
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
            "api.AccountTransaction_Delete",
            new { ShipCode = shipCode, TransactionId = transactionId },
            cancellationToken);

    private static AccountTransaction ToModel(TransactionRow row) => new()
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
