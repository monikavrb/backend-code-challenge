using ShipManagement.Core.Models;

namespace ShipManagement.Core.Abstractions;

public interface IRoleRepository
{
    Task<IReadOnlyList<Role>> ListAsync(CancellationToken cancellationToken);
}
