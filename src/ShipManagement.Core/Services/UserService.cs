using Microsoft.Extensions.Logging;
using ShipManagement.Core.Abstractions;
using ShipManagement.Core.Models;
using ShipManagement.Core.Requests;
using ShipManagement.Core.Responses;

namespace ShipManagement.Core.Services;

public sealed partial class UserService(
    IUserRepository users,
    IUserShipRepository userShips,
    ILogger<UserService> logger)
{
    public async Task<UserResponse> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken)
    {
        var user = await users.CreateAsync(request.Name!.Trim(), request.RoleId!.Value, cancellationToken);
        LogUserCreated(user.UserId, user.RoleName);
        return user;
    }

    public Task<UserResponse> GetByIdAsync(int userId, CancellationToken cancellationToken) =>
        users.GetByIdAsync(userId, cancellationToken);

    public Task<PagedResult<UserResponse>> ListAsync(PageQuery query, CancellationToken cancellationToken) =>
        users.ListAsync(query.ToPageRequest(), cancellationToken);

    /// <returns>True when the assignment is new, false when it already existed.</returns>
    public async Task<bool> AssignShipAsync(int userId, string shipCode, CancellationToken cancellationToken)
    {
        var created = await userShips.AssignAsync(userId, shipCode, cancellationToken);

        if (created)
        {
            LogShipAssigned(shipCode, userId);
        }

        return created;
    }

    public async Task UnassignShipAsync(int userId, string shipCode, CancellationToken cancellationToken)
    {
        await userShips.UnassignAsync(userId, shipCode, cancellationToken);
        LogShipUnassigned(shipCode, userId);
    }

    public Task<PagedResult<ShipResponse>> ListShipsAsync(
        int userId, ShipListQuery query, CancellationToken cancellationToken) =>
        userShips.ListByUserAsync(userId, query.Status.ToStatus(), query.ToPageRequest(), cancellationToken);

    [LoggerMessage(Level = LogLevel.Information, Message = "Created user {UserId} with role {RoleName}")]
    private partial void LogUserCreated(int userId, string roleName);

    [LoggerMessage(Level = LogLevel.Information, Message = "Assigned ship {ShipCode} to user {UserId}")]
    private partial void LogShipAssigned(string shipCode, int userId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Removed ship {ShipCode} from user {UserId}")]
    private partial void LogShipUnassigned(string shipCode, int userId);
}
