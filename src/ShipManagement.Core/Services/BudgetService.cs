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

    public Task<Budget> GetAsync(
        string shipCode, string accountNumber, string period, CancellationToken cancellationToken) =>
        budgets.GetAsync(shipCode, accountNumber, AccountPeriod.Parse(period), cancellationToken);

    public Task<PagedResult<Budget>> ListAsync(
        string shipCode, PostingListQuery query, CancellationToken cancellationToken) =>
        budgets.ListAsync(shipCode, query.ToPeriodStart(), query.AccountNumber, query.ToPageRequest(), cancellationToken);

    /// <summary>Removes the budget, so the reports show it as missing rather than zero.</summary>
    public async Task DeleteAsync(
        string shipCode, string accountNumber, string period, CancellationToken cancellationToken)
    {
        await budgets.DeleteAsync(shipCode, accountNumber, AccountPeriod.Parse(period), cancellationToken);
        LogBudgetDeleted(shipCode, accountNumber, period);
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Set budget for ship {ShipCode}, account {AccountNumber}, period {Period} to {Value}, created {Created}")]
    private partial void LogBudgetSet(string shipCode, string accountNumber, string period, decimal value, bool created);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Deleted budget for ship {ShipCode}, account {AccountNumber}, period {Period}")]
    private partial void LogBudgetDeleted(string shipCode, string accountNumber, string period);
}
