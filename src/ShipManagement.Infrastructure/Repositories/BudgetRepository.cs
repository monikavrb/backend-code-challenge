using System.Data;
using Dapper;
using ShipManagement.Core.Abstractions;
using ShipManagement.Core.Models;
using ShipManagement.Core.Responses;
using ShipManagement.Core.Validation;
using ShipManagement.Infrastructure.Data;

namespace ShipManagement.Infrastructure.Repositories;

public sealed class BudgetRepository(StoredProcedureExecutor database) : IBudgetRepository
{
    public async Task<BudgetSetResult> SetAsync(BudgetKey key, decimal value, CancellationToken cancellationToken)
    {
        var parameters = new DynamicParameters(new
        {
            key.ShipCode,
            key.AccountNumber,
            AccountPeriod = key.Period,
            BudgetValue = value,
        });
        parameters.Add(
            StoredProcedures.Parameters.Created, dbType: DbType.Boolean, direction: ParameterDirection.Output);

        var row = await database.QuerySingleAsync<BudgetRow>(StoredProcedures.Budget.Set, parameters, cancellationToken);

        return new BudgetSetResult(ToResponse(row), parameters.Get<bool>(StoredProcedures.Parameters.Created));
    }

    public async Task<BudgetResponse> GetAsync(BudgetKey key, CancellationToken cancellationToken) =>
        ToResponse(await database.QuerySingleAsync<BudgetRow>(
            StoredProcedures.Budget.Get,
            new { key.ShipCode, key.AccountNumber, AccountPeriod = key.Period },
            cancellationToken));

    public async Task<PagedResult<BudgetResponse>> ListAsync(
        string shipCode, BudgetListFilter filter, PageRequest page, CancellationToken cancellationToken)
    {
        var rows = await database.QueryPageAsync<BudgetRow>(
            StoredProcedures.Budget.List,
            new { ShipCode = shipCode, AccountPeriod = filter.Period, filter.AccountNumber },
            page,
            cancellationToken);

        return rows.Map(ToResponse);
    }

    public Task DeleteAsync(BudgetKey key, CancellationToken cancellationToken) =>
        database.ExecuteAsync(
            StoredProcedures.Budget.Delete,
            new { key.ShipCode, key.AccountNumber, AccountPeriod = key.Period },
            cancellationToken);

    private static BudgetResponse ToResponse(BudgetRow row) => new()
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
