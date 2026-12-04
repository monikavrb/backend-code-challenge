using System.Net.Mime;
using Microsoft.AspNetCore.Mvc;
using ShipManagement.Core.Models;
using ShipManagement.Core.Requests;
using ShipManagement.Core.Responses;
using ShipManagement.Core.Services;
using ShipManagement.Core.Validation;

namespace ShipManagement.Api.Controllers;

/// <summary>
/// Actual amounts. A month may hold several transactions for the same account, and the reports
/// add them up. Each transaction is corrected or deleted on its own, by id. Inactive ships are accepted.
/// </summary>
[Route(ApiRoutes.AccountTransactions)]
public sealed class AccountTransactionsController(AccountTransactionService transactions) : ApiControllerBase
{
    private const string ById = "{transactionId:long}";

    /// <summary>Posts a transaction to a child account.</summary>
    [HttpPost]
    [ProducesResponseType<AccountTransactionResponse>(StatusCodes.Status201Created, MediaTypeNames.Application.Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, MediaTypeNames.Application.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, MediaTypeNames.Application.ProblemJson)]
    public async Task<ActionResult<AccountTransactionResponse>> Create(
        [ShipCode] string shipCode, AccountTransactionRequest request, CancellationToken cancellationToken)
    {
        var transaction = await transactions.CreateAsync(shipCode, request, cancellationToken);
        return CreatedAtAction(
            nameof(GetById),
            new { shipCode = transaction.ShipCode, transactionId = transaction.TransactionId },
            transaction);
    }

    /// <summary>Lists a ship's transactions, optionally only one period, account or reference.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<AccountTransactionResponse>>(StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, MediaTypeNames.Application.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, MediaTypeNames.Application.ProblemJson)]
    public async Task<ActionResult<PagedResult<AccountTransactionResponse>>> List(
        [ShipCode] string shipCode, [FromQuery] AccountTransactionListQuery query, CancellationToken cancellationToken) =>
        Ok(await transactions.ListAsync(shipCode, query, cancellationToken));

    /// <summary>Gets one transaction.</summary>
    [HttpGet(ById)]
    [ProducesResponseType<AccountTransactionResponse>(StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, MediaTypeNames.Application.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, MediaTypeNames.Application.ProblemJson)]
    public async Task<ActionResult<AccountTransactionResponse>> GetById(
        [ShipCode] string shipCode, long transactionId, CancellationToken cancellationToken) =>
        Ok(await transactions.GetByIdAsync(shipCode, transactionId, cancellationToken));

    /// <summary>Corrects the account, period and value of one transaction.</summary>
    /// <remarks>
    /// Every value is replaced. The previous version is kept in the transaction history, and the
    /// other transactions of the month are not changed. The ship cannot be changed: delete the
    /// transaction and post it to the other ship.
    /// </remarks>
    [HttpPut(ById)]
    [ProducesResponseType<AccountTransactionResponse>(StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, MediaTypeNames.Application.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, MediaTypeNames.Application.ProblemJson)]
    public async Task<ActionResult<AccountTransactionResponse>> Update(
        [ShipCode] string shipCode,
        long transactionId,
        AccountTransactionRequest request,
        CancellationToken cancellationToken) =>
        Ok(await transactions.UpdateAsync(shipCode, transactionId, request, cancellationToken));

    /// <summary>Deletes one transaction. It is kept in the transaction history.</summary>
    [HttpDelete(ById)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, MediaTypeNames.Application.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, MediaTypeNames.Application.ProblemJson)]
    public async Task<IActionResult> Delete(
        [ShipCode] string shipCode, long transactionId, CancellationToken cancellationToken)
    {
        await transactions.DeleteAsync(shipCode, transactionId, cancellationToken);
        return NoContent();
    }
}
