using ShipManagement.Core.Abstractions;
using ShipManagement.Core.Models;
using ShipManagement.Infrastructure.Data;

namespace ShipManagement.Infrastructure.Repositories;

public sealed class RoleRepository(StoredProcedureExecutor database) : IRoleRepository
{
    public Task<IReadOnlyList<Role>> ListAsync(CancellationToken cancellationToken) =>
        database.QueryListAsync<Role>("api.Role_List", parameters: null, cancellationToken);
}
