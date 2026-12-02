using Microsoft.AspNetCore.Mvc;
using ShipManagement.Core.Models;
using ShipManagement.Core.Services;

namespace ShipManagement.Api.Controllers;

[Route("api/v1/roles")]
public sealed class RolesController(RoleService roles) : ApiControllerBase
{
    /// <summary>Lists every role, ordered by name. Send a role's id when creating a user.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<Role>>(StatusCodes.Status200OK, "application/json")]
    public async Task<ActionResult<IReadOnlyList<Role>>> List(CancellationToken cancellationToken) =>
        Ok(await roles.ListAsync(cancellationToken));
}
