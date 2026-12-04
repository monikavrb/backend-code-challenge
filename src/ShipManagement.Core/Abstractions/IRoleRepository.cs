using ShipManagement.Core.Responses;

namespace ShipManagement.Core.Abstractions;

public interface IRoleRepository
{
    Task<IReadOnlyList<RoleResponse>> ListAsync(CancellationToken cancellationToken);
}
