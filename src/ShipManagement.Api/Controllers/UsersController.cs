using System.Net.Mime;
using Microsoft.AspNetCore.Mvc;
using ShipManagement.Core.Models;
using ShipManagement.Core.Requests;
using ShipManagement.Core.Responses;
using ShipManagement.Core.Services;
using ShipManagement.Core.Validation;

namespace ShipManagement.Api.Controllers;

[Route(ApiRoutes.Users)]
public sealed class UsersController(UserService users) : ApiControllerBase
{
    private const string ById = "{userId:int}";
    private const string AssignedShips = ById + "/ships";
    private const string AssignedShip = AssignedShips + "/{" + ApiRoutes.ShipCode + "}";

    /// <summary>Adds a user.</summary>
    /// <remarks>
    /// Send the role as <c>roleId</c>, taken from an item returned by
    /// <c>GET /api/v1/roles</c>. An id that matches no role returns 400.
    /// </remarks>
    [HttpPost]
    [ProducesResponseType<UserResponse>(StatusCodes.Status201Created, MediaTypeNames.Application.Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, MediaTypeNames.Application.ProblemJson)]
    public async Task<ActionResult<UserResponse>> Create(CreateUserRequest request, CancellationToken cancellationToken)
    {
        var user = await users.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { userId = user.UserId }, user);
    }

    /// <summary>Lists users.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<UserResponse>>(StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, MediaTypeNames.Application.ProblemJson)]
    public async Task<ActionResult<PagedResult<UserResponse>>> List(
        [FromQuery] PageQuery query, CancellationToken cancellationToken) =>
        Ok(await users.ListAsync(query, cancellationToken));

    /// <summary>Gets one user.</summary>
    [HttpGet(ById)]
    [ProducesResponseType<UserResponse>(StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, MediaTypeNames.Application.ProblemJson)]
    public async Task<ActionResult<UserResponse>> GetById(int userId, CancellationToken cancellationToken) =>
        Ok(await users.GetByIdAsync(userId, cancellationToken));

    /// <summary>
    /// Lists the ships assigned to a user, of every status, or only Active or Inactive ones with <c>status</c>.
    /// </summary>
    [HttpGet(AssignedShips)]
    [ProducesResponseType<PagedResult<ShipResponse>>(StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, MediaTypeNames.Application.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, MediaTypeNames.Application.ProblemJson)]
    public async Task<ActionResult<PagedResult<ShipResponse>>> ListShips(
        int userId, [FromQuery] ShipListQuery query, CancellationToken cancellationToken) =>
        Ok(await users.ListShipsAsync(userId, query, cancellationToken));

    /// <summary>Assigns an active ship to a user. Repeating the call has no further effect.</summary>
    /// <response code="201">The ship is now assigned.</response>
    /// <response code="204">The ship was already assigned.</response>
    [HttpPut(AssignedShip)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, MediaTypeNames.Application.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, MediaTypeNames.Application.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, MediaTypeNames.Application.ProblemJson)]
    public async Task<IActionResult> AssignShip(
        int userId, [ShipCode] string shipCode, CancellationToken cancellationToken) =>
        await users.AssignShipAsync(userId, shipCode, cancellationToken)
            ? CreatedAtAction(nameof(ListShips), new { userId }, value: null)
            : NoContent();

    /// <summary>Removes a ship from a user.</summary>
    [HttpDelete(AssignedShip)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, MediaTypeNames.Application.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, MediaTypeNames.Application.ProblemJson)]
    public async Task<IActionResult> UnassignShip(
        int userId, [ShipCode] string shipCode, CancellationToken cancellationToken)
    {
        await users.UnassignShipAsync(userId, shipCode, cancellationToken);
        return NoContent();
    }
}
