using Microsoft.Extensions.Logging;
using ShipManagement.Core.Abstractions;
using ShipManagement.Core.Models;
using ShipManagement.Core.Requests;
using ShipManagement.Core.Responses;
using ShipManagement.Core.Validation;

namespace ShipManagement.Core.Services;

public sealed partial class BudgetService(IBudgetRepository budgets, ILogger<BudgetService> logger)
{
    /// <summary>Creates the budget for the account and month, or replaces its value.</summary>
    public async Task<BudgetSetResult> SetAsync(
        BudgetKey key, SetBudgetRequest request, CancellationToken cancellationToken)
    {
        var result = await budgets.SetAsync(key, request.Value!.Value, cancellationToken);

        LogBudgetSet(
            result.Budget.ShipCode, result.Budget.AccountNumber, result.Budget.Period, result.Budget.Value, result.Created);
        return result;
    }

    public Task<BudgetResponse> GetAsync(BudgetKey key, CancellationToken cancellationToken) =>
        budgets.GetAsync(key, cancellationToken);

    public Task<PagedResult<BudgetResponse>> ListAsync(
        string shipCode, PostingListQuery query, CancellationToken cancellationToken)
    {
        var filter = new BudgetListFilter(query.ToPeriodStart(), query.AccountNumber);

        return budgets.ListAsync(shipCode, filter, query.ToPageRequest(), cancellationToken);
    }

    /// <summary>Removes the budget, so the reports show it as missing rather than zero.</summary>
    public async Task DeleteAsync(BudgetKey key, CancellationToken cancellationToken)
    {
        await budgets.DeleteAsync(key, cancellationToken);
        LogBudgetDeleted(key.ShipCode, key.AccountNumber, AccountPeriod.ToText(key.Period));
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
