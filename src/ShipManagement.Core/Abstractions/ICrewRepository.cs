using ShipManagement.Core.Models;

namespace ShipManagement.Core.Abstractions;

public interface ICrewRepository
{
    Task<PagedResult<CrewListItem>> ListByShipAsync(
        string shipCode, CrewListFilter filter, PageRequest page, CancellationToken cancellationToken);
}
