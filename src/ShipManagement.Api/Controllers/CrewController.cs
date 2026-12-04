using Microsoft.AspNetCore.Mvc;
using ShipManagement.Core.Models;
using ShipManagement.Core.Requests;
using ShipManagement.Core.Responses;
using ShipManagement.Core.Services;
using ShipManagement.Core.Validation;

namespace ShipManagement.Api.Controllers;

[Route("api/v1/ships/{shipCode}/crew")]
public sealed class CrewController(CrewService crew) : ApiControllerBase
{
    /// <summary>Lists crew who are onboard or due for relief today on an active ship.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<CrewListItemResponse>>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<PagedResult<CrewListItemResponse>>> List(
        [ShipCode] string shipCode, [FromQuery] CrewListQuery query, CancellationToken cancellationToken) =>
        Ok(await crew.ListByShipAsync(shipCode, query, cancellationToken));
}
