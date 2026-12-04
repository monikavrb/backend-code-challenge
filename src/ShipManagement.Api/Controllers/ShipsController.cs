using System.Net.Mime;
using Microsoft.AspNetCore.Mvc;
using ShipManagement.Core.Models;
using ShipManagement.Core.Requests;
using ShipManagement.Core.Responses;
using ShipManagement.Core.Services;
using ShipManagement.Core.Validation;

namespace ShipManagement.Api.Controllers;

[Route(ApiRoutes.Ships)]
public sealed class ShipsController(ShipService ships) : ApiControllerBase
{
    private const string ByCode = "{" + ApiRoutes.ShipCode + "}";

    /// <summary>Adds a ship.</summary>
    [HttpPost]
    [ProducesResponseType<ShipResponse>(StatusCodes.Status201Created, MediaTypeNames.Application.Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, MediaTypeNames.Application.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, MediaTypeNames.Application.ProblemJson)]
    public async Task<ActionResult<ShipResponse>> Create(CreateShipRequest request, CancellationToken cancellationToken)
    {
        var ship = await ships.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetByCode), new { shipCode = ship.ShipCode }, ship);
    }

    /// <summary>Lists ships of every status, or only Active or Inactive ones with <c>status</c>.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<ShipResponse>>(StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, MediaTypeNames.Application.ProblemJson)]
    public async Task<ActionResult<PagedResult<ShipResponse>>> List(
        [FromQuery] ShipListQuery query, CancellationToken cancellationToken) =>
        Ok(await ships.ListAsync(query, cancellationToken));

    /// <summary>Gets one ship.</summary>
    [HttpGet(ByCode)]
    [ProducesResponseType<ShipResponse>(StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, MediaTypeNames.Application.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, MediaTypeNames.Application.ProblemJson)]
    public async Task<ActionResult<ShipResponse>> GetByCode(
        [ShipCode] string shipCode, CancellationToken cancellationToken) =>
        Ok(await ships.GetByCodeAsync(shipCode, cancellationToken));
}
