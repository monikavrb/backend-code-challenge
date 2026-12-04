using ShipManagement.Core.Models;
using ShipManagement.Core.Responses;

namespace ShipManagement.Core.Abstractions;

public interface ICrewRepository
{
    Task<PagedResult<CrewListItemResponse>> ListByShipAsync(
        string shipCode, CrewListFilter filter, PageRequest page, CancellationToken cancellationToken);
}
