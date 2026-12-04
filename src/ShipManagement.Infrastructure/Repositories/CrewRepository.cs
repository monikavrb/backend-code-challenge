using ShipManagement.Core.Abstractions;
using ShipManagement.Core.Models;
using ShipManagement.Core.Responses;
using ShipManagement.Infrastructure.Data;

namespace ShipManagement.Infrastructure.Repositories;

public sealed class CrewRepository(StoredProcedureExecutor database) : ICrewRepository
{
    public Task<PagedResult<CrewListItemResponse>> ListByShipAsync(
        string shipCode, CrewListFilter filter, PageRequest page, CancellationToken cancellationToken) =>
        database.QueryPageAsync<CrewListItemResponse>(
            StoredProcedures.Crew.ListByShip,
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
