using Microsoft.AspNetCore.Mvc;
using ShipManagement.Core.Models;
using ShipManagement.Core.Requests;
using ShipManagement.Core.Services;
using ShipManagement.Core.Validation;

namespace ShipManagement.Api.Controllers;

[Route("api/v1/ships/{shipCode}/budgets")]
public sealed class BudgetsController(BudgetService budgets) : ApiControllerBase
{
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

        // No Location header: the URL of this request identifies the budget (RFC 9110, 15.3.2).
        return result.Created ? StatusCode(StatusCodes.Status201Created, result.Budget) : Ok(result.Budget);
    }
}
