using System.Data;
using Dapper;
using ShipManagement.Core.Abstractions;
using ShipManagement.Core.Models;
using ShipManagement.Core.Validation;
using ShipManagement.Infrastructure.Data;

namespace ShipManagement.Infrastructure.Repositories;

public sealed class BudgetRepository(StoredProcedureExecutor database) : IBudgetRepository
{
    public async Task<BudgetSetResult> SetAsync(
        string shipCode, string accountNumber, DateOnly period, decimal value, CancellationToken cancellationToken)
    {
        var parameters = new DynamicParameters(new
        {
            ShipCode = shipCode,
            AccountNumber = accountNumber,
            AccountPeriod = period,
            BudgetValue = value,
        });
        parameters.Add("Created", dbType: DbType.Boolean, direction: ParameterDirection.Output);

        var row = await database.QuerySingleAsync<BudgetRow>("api.Budget_Set", parameters, cancellationToken);

        return new BudgetSetResult(ToModel(row), parameters.Get<bool>("Created"));
    }

    public async Task<Budget> GetAsync(
        string shipCode, string accountNumber, DateOnly period, CancellationToken cancellationToken) =>
        ToModel(await database.QuerySingleAsync<BudgetRow>(
            "api.Budget_Get",
            new { ShipCode = shipCode, AccountNumber = accountNumber, AccountPeriod = period },
            cancellationToken));

    public async Task<PagedResult<Budget>> ListAsync(
        string shipCode, DateOnly? period, string? accountNumber, PageRequest page, CancellationToken cancellationToken)
    {
        var rows = await database.QueryPageAsync<BudgetRow>(
            "api.Budget_List",
            new { ShipCode = shipCode, AccountPeriod = period, AccountNumber = accountNumber },
            page,
            cancellationToken);

        return new PagedResult<Budget>(
            [.. rows.Items.Select(ToModel)], rows.PageNumber, rows.PageSize, rows.TotalCount);
    }

    public Task DeleteAsync(string shipCode, string accountNumber, DateOnly period, CancellationToken cancellationToken) =>
        database.ExecuteAsync(
            "api.Budget_Delete",
            new { ShipCode = shipCode, AccountNumber = accountNumber, AccountPeriod = period },
            cancellationToken);

    private static Budget ToModel(BudgetRow row) => new()
    {
        ShipCode = row.ShipCode,
        AccountNumber = row.AccountNumber,
        Period = AccountPeriod.ToText(row.AccountPeriod),
        Value = row.BudgetValue,
    };

    private sealed class BudgetRow
    {
        public required string ShipCode { get; init; }

        public required string AccountNumber { get; init; }

        public required DateOnly AccountPeriod { get; init; }

        public required decimal BudgetValue { get; init; }
    }
}
