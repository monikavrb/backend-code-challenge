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

        var budget = new Budget
        {
            ShipCode = row.ShipCode,
            AccountNumber = row.AccountNumber,
            Period = AccountPeriod.ToText(row.AccountPeriod),
            Value = row.BudgetValue,
        };

        return new BudgetSetResult(budget, parameters.Get<bool>("Created"));
    }

    private sealed class BudgetRow
    {
        public required string ShipCode { get; init; }

        public required string AccountNumber { get; init; }

        public required DateOnly AccountPeriod { get; init; }

        public required decimal BudgetValue { get; init; }
    }
}
