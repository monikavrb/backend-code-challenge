using System.Net.Mime;
using Microsoft.AspNetCore.Mvc;
using ShipManagement.Core.Models;
using ShipManagement.Core.Requests;
using ShipManagement.Core.Responses;
using ShipManagement.Core.Services;
using ShipManagement.Core.Validation;

namespace ShipManagement.Api.Controllers;

[Route(ApiRoutes.Crew)]
public sealed class CrewController(CrewService crew) : ApiControllerBase
{
    /// <summary>Lists crew who are onboard or due for relief today on an active ship.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<CrewListItemResponse>>(StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, MediaTypeNames.Application.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, MediaTypeNames.Application.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, MediaTypeNames.Application.ProblemJson)]
    public async Task<ActionResult<PagedResult<CrewListItemResponse>>> List(
        [ShipCode] string shipCode, [FromQuery] CrewListQuery query, CancellationToken cancellationToken) =>
        Ok(await crew.ListByShipAsync(shipCode, query, cancellationToken));
}
