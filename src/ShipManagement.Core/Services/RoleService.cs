using ShipManagement.Core.Abstractions;
using ShipManagement.Core.Responses;

namespace ShipManagement.Core.Services;

public sealed class RoleService(IRoleRepository roles)
{
    public Task<IReadOnlyList<RoleResponse>> ListAsync(CancellationToken cancellationToken) =>
        roles.ListAsync(cancellationToken);
}
