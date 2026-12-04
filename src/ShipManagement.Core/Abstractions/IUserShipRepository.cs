using ShipManagement.Core.Models;
using ShipManagement.Core.Responses;

namespace ShipManagement.Core.Abstractions;

public interface IUserShipRepository
{
    /// <returns>True when the assignment is new, false when it already existed.</returns>
    Task<bool> AssignAsync(int userId, string shipCode, CancellationToken cancellationToken);

    Task UnassignAsync(int userId, string shipCode, CancellationToken cancellationToken);

    /// <param name="status">Null returns assigned ships of every status.</param>
    Task<PagedResult<ShipResponse>> ListByUserAsync(
        int userId, ShipStatus? status, PageRequest page, CancellationToken cancellationToken);
}
