using System.Net.Mime;
using Microsoft.AspNetCore.Mvc;
using ShipManagement.Core.Models;
using ShipManagement.Core.Requests;
using ShipManagement.Core.Responses;
using ShipManagement.Core.Services;
using ShipManagement.Core.Validation;

namespace ShipManagement.Api.Controllers;

/// <summary>
/// A ship has one budget per child account and month. Inactive ships are accepted, so their
/// budgets can be managed and read here even though the reports only cover active ships.
/// </summary>
[Route(ApiRoutes.Budgets)]
public sealed class BudgetsController(BudgetService budgets) : ApiControllerBase
{
    /// <summary>Lists a ship's budgets, optionally only one period or account.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<BudgetResponse>>(StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, MediaTypeNames.Application.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, MediaTypeNames.Application.ProblemJson)]
    public async Task<ActionResult<PagedResult<BudgetResponse>>> List(
        [ShipCode] string shipCode, [FromQuery] PostingListQuery query, CancellationToken cancellationToken) =>
        Ok(await budgets.ListAsync(shipCode, query, cancellationToken));

    /// <summary>Gets the budget for one account and month.</summary>
    /// <response code="404">The ship does not exist, or no budget is set for this account and month.</response>
    [HttpGet(BudgetRoute.Template)]
    [ProducesResponseType<BudgetResponse>(StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, MediaTypeNames.Application.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, MediaTypeNames.Application.ProblemJson)]
    public async Task<ActionResult<BudgetResponse>> Get([FromRoute] BudgetRoute route, CancellationToken cancellationToken) =>
        Ok(await budgets.GetAsync(route.ToKey(), cancellationToken));

    /// <summary>Sets a ship's budget for one child account and month.</summary>
    /// <remarks>
    /// A month has one budget per account. Sending a new value replaces the current one, and
    /// the replaced value is kept in the budget history. Inactive ships are accepted.
    /// </remarks>
    /// <param name="route">The ship, child account and month.</param>
    /// <param name="request">The budget value.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <response code="200">The budget already existed and now has this value.</response>
    /// <response code="201">The budget is new.</response>
    [HttpPut(BudgetRoute.Template)]
    [ProducesResponseType<BudgetResponse>(StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    [ProducesResponseType<BudgetResponse>(StatusCodes.Status201Created, MediaTypeNames.Application.Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, MediaTypeNames.Application.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, MediaTypeNames.Application.ProblemJson)]
    public async Task<ActionResult<BudgetResponse>> Set(
        [FromRoute] BudgetRoute route, SetBudgetRequest request, CancellationToken cancellationToken)
    {
        var result = await budgets.SetAsync(route.ToKey(), request, cancellationToken);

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
    [HttpDelete(BudgetRoute.Template)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, MediaTypeNames.Application.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, MediaTypeNames.Application.ProblemJson)]
    public async Task<IActionResult> Delete([FromRoute] BudgetRoute route, CancellationToken cancellationToken)
    {
        await budgets.DeleteAsync(route.ToKey(), cancellationToken);
        return NoContent();
    }
}
