using Microsoft.AspNetCore.Mvc;
using ShipManagement.Core.Models;
using ShipManagement.Core.Requests;
using ShipManagement.Core.Services;
using ShipManagement.Core.Validation;

namespace ShipManagement.Api.Controllers;

/// <summary>
/// A ship has one budget per child account and month. Inactive ships are accepted, so their
/// budgets can be managed and read here even though the reports only cover active ships.
/// </summary>
[Route("api/v1/ships/{shipCode}/budgets")]
public sealed class BudgetsController(BudgetService budgets) : ApiControllerBase
{
    /// <summary>Lists a ship's budgets, optionally only one period or account.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<Budget>>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<PagedResult<Budget>>> List(
        [ShipCode] string shipCode, [FromQuery] PostingListQuery query, CancellationToken cancellationToken) =>
        Ok(await budgets.ListAsync(shipCode, query, cancellationToken));

    /// <summary>Gets the budget for one account and month.</summary>
    /// <response code="404">The ship does not exist, or no budget is set for this account and month.</response>
    [HttpGet("{accountNumber}/{period}")]
    [ProducesResponseType<Budget>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<Budget>> Get(
        [ShipCode] string shipCode,
        [AccountNumber] string accountNumber,
        [AccountPeriod] string period,
        CancellationToken cancellationToken) =>
        Ok(await budgets.GetAsync(shipCode, accountNumber, period, cancellationToken));

    /// <summary>Sets a ship's budget for one child account and month.</summary>
    /// <remarks>
    /// A month has one budget per account. Sending a new value replaces the current one, and
    /// the replaced value is kept in the budget history. Inactive ships are accepted.
    /// </remarks>
    /// <param name="shipCode">Ship code, for example SHIP01.</param>
    /// <param name="accountNumber">A child account, for example 7120000.</param>
    /// <param name="period">Accounting period as yyyy-MM, for example 2025-07.</param>
    /// <param name="request">The budget value.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <response code="200">The budget already existed and now has this value.</response>
    /// <response code="201">The budget is new.</response>
    [HttpPut("{accountNumber}/{period}")]
    [ProducesResponseType<Budget>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<Budget>(StatusCodes.Status201Created, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<Budget>> Set(
        [ShipCode] string shipCode,
        [AccountNumber] string accountNumber,
        [AccountPeriod] string period,
        SetBudgetRequest request,
        CancellationToken cancellationToken)
    {
        var result = await budgets.SetAsync(shipCode, accountNumber, period, request, cancellationToken);

        return result.Created
            ? CreatedAtAction(
                nameof(Get),
                new { shipCode = result.Budget.ShipCode, accountNumber = result.Budget.AccountNumber, period = result.Budget.Period },
                result.Budget)
            : Ok(result.Budget);
    }

    /// <summary>Deletes the budget for one account and month.</summary>
    /// <remarks>
    /// The reports then show no budget (null) for that month, which is not the same as a budget
    /// of 0. The deleted value is kept in the budget history.
    /// </remarks>
    /// <response code="404">The ship does not exist, or no budget is set for this account and month.</response>
    [HttpDelete("{accountNumber}/{period}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> Delete(
        [ShipCode] string shipCode,
        [AccountNumber] string accountNumber,
        [AccountPeriod] string period,
        CancellationToken cancellationToken)
    {
        await budgets.DeleteAsync(shipCode, accountNumber, period, cancellationToken);
        return NoContent();
    }
}
