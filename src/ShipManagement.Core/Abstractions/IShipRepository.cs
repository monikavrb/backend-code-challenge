using ShipManagement.Core.Models;

namespace ShipManagement.Core.Abstractions;

public interface IShipRepository
{
    Task<Ship> CreateAsync(Ship ship, CancellationToken cancellationToken);

    Task<Ship> GetByCodeAsync(string shipCode, CancellationToken cancellationToken);

    /// <param name="status">Null returns ships of every status.</param>
    Task<PagedResult<Ship>> ListAsync(ShipStatus? status, PageRequest page, CancellationToken cancellationToken);
}
