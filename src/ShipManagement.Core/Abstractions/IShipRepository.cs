using ShipManagement.Core.Models;
using ShipManagement.Core.Responses;

namespace ShipManagement.Core.Abstractions;

public interface IShipRepository
{
    Task<ShipResponse> CreateAsync(ShipInput ship, CancellationToken cancellationToken);

    Task<ShipResponse> GetByCodeAsync(string shipCode, CancellationToken cancellationToken);

    /// <param name="status">Null returns ships of every status.</param>
    Task<PagedResult<ShipResponse>> ListAsync(ShipStatus? status, PageRequest page, CancellationToken cancellationToken);
}
