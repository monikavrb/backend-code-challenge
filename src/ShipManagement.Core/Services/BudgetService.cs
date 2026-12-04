using Microsoft.Extensions.Logging;
using ShipManagement.Core.Abstractions;
using ShipManagement.Core.Models;
using ShipManagement.Core.Requests;
using ShipManagement.Core.Validation;

namespace ShipManagement.Core.Services;

public sealed partial class BudgetService(IBudgetRepository budgets, ILogger<BudgetService> logger)
{
    /// <summary>Creates the budget for the account and month, or replaces its value.</summary>
    public async Task<BudgetSetResult> SetAsync(
        string shipCode,
        string accountNumber,
        string period,
        SetBudgetRequest request,
        CancellationToken cancellationToken)
    {
        var result = await budgets.SetAsync(
            shipCode, accountNumber, AccountPeriod.Parse(period), request.Value!.Value, cancellationToken);

        LogBudgetSet(
            result.Budget.ShipCode, result.Budget.AccountNumber, result.Budget.Period, result.Budget.Value, result.Created);
        return result;
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Set budget for ship {ShipCode}, account {AccountNumber}, period {Period} to {Value}, created {Created}")]
    private partial void LogBudgetSet(string shipCode, string accountNumber, string period, decimal value, bool created);
}
