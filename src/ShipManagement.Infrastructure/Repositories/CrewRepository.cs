using ShipManagement.Core.Abstractions;
using ShipManagement.Core.Models;
using ShipManagement.Infrastructure.Data;

namespace ShipManagement.Infrastructure.Repositories;

public sealed class CrewRepository(StoredProcedureExecutor database) : ICrewRepository
{
    public Task<PagedResult<CrewListItem>> ListByShipAsync(
        string shipCode, CrewListFilter filter, PageRequest page, CancellationToken cancellationToken) =>
        database.QueryPageAsync<CrewListItem>(
            "api.Crew_ListByShip",
            new
            {
                ShipCode = shipCode,
                SortBy = filter.SortBy?.ToString(),
                SortDirection = filter.SortDirection.ToString(),
                filter.Search,
            },
            page,
            cancellationToken);
}
