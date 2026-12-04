using Microsoft.AspNetCore.Mvc;
using ShipManagement.Core.Models;
using ShipManagement.Core.Requests;
using ShipManagement.Core.Responses;
using ShipManagement.Core.Services;
using ShipManagement.Core.Validation;

namespace ShipManagement.Api.Controllers;

[Route("api/v1/ships")]
public sealed class ShipsController(ShipService ships) : ApiControllerBase
{
    /// <summary>Adds a ship.</summary>
    [HttpPost]
    [ProducesResponseType<ShipResponse>(StatusCodes.Status201Created, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<ShipResponse>> Create(CreateShipRequest request, CancellationToken cancellationToken)
    {
        var ship = await ships.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetByCode), new { shipCode = ship.ShipCode }, ship);
    }

    /// <summary>Lists ships of every status, or only Active or Inactive ones with <c>status</c>.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<ShipResponse>>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<PagedResult<ShipResponse>>> List(
        [FromQuery] ShipListQuery query, CancellationToken cancellationToken) =>
        Ok(await ships.ListAsync(query, cancellationToken));

    /// <summary>Gets one ship.</summary>
    [HttpGet("{shipCode}")]
    [ProducesResponseType<ShipResponse>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<ShipResponse>> GetByCode(
        [ShipCode] string shipCode, CancellationToken cancellationToken) =>
        Ok(await ships.GetByCodeAsync(shipCode, cancellationToken));
}
