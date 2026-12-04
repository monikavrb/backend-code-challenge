using ShipManagement.Core.Abstractions;
using ShipManagement.Core.Responses;
using ShipManagement.Infrastructure.Data;

namespace ShipManagement.Infrastructure.Repositories;

public sealed class RoleRepository(StoredProcedureExecutor database) : IRoleRepository
{
    public Task<IReadOnlyList<RoleResponse>> ListAsync(CancellationToken cancellationToken) =>
        database.QueryListAsync<RoleResponse>(StoredProcedures.Role.List, parameters: null, cancellationToken);
}
