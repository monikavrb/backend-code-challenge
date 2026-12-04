using ShipManagement.Core.Abstractions;
using ShipManagement.Core.Models;

namespace ShipManagement.Core.Services;

public sealed class RoleService(IRoleRepository roles)
{
    public Task<IReadOnlyList<Role>> ListAsync(CancellationToken cancellationToken) =>
        roles.ListAsync(cancellationToken);
}
