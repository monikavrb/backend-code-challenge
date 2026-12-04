using System.Data;
using Dapper;
using ShipManagement.Core.Abstractions;
using ShipManagement.Core.Models;
using ShipManagement.Core.Responses;
using ShipManagement.Infrastructure.Data;

namespace ShipManagement.Infrastructure.Repositories;

public sealed class UserShipRepository(StoredProcedureExecutor database) : IUserShipRepository
{
    public async Task<bool> AssignAsync(int userId, string shipCode, CancellationToken cancellationToken)
    {
        var parameters = new DynamicParameters(new { UserId = userId, ShipCode = shipCode });
        parameters.Add(
            StoredProcedures.Parameters.Created, dbType: DbType.Boolean, direction: ParameterDirection.Output);

        await database.ExecuteAsync(StoredProcedures.UserShip.Assign, parameters, cancellationToken);

        return parameters.Get<bool>(StoredProcedures.Parameters.Created);
    }

    public Task UnassignAsync(int userId, string shipCode, CancellationToken cancellationToken) =>
        database.ExecuteAsync(
            StoredProcedures.UserShip.Unassign, new { UserId = userId, ShipCode = shipCode }, cancellationToken);

    public Task<PagedResult<ShipResponse>> ListByUserAsync(
        int userId, ShipStatus? status, PageRequest page, CancellationToken cancellationToken) =>
        database.QueryPageAsync<ShipResponse>(
            StoredProcedures.UserShip.ListByUser,
            new { UserId = userId, Status = status?.ToString() },
            page,
            cancellationToken);
}
