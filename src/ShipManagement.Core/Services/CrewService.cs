using ShipManagement.Core.Abstractions;
using ShipManagement.Core.Models;
using ShipManagement.Core.Requests;
using ShipManagement.Core.Responses;

namespace ShipManagement.Core.Services;

public sealed class CrewService(ICrewRepository crew)
{
    public Task<PagedResult<CrewListItemResponse>> ListByShipAsync(
        string shipCode, CrewListQuery query, CancellationToken cancellationToken)
    {
        var search = string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim();
        var filter = new CrewListFilter(query.SortBy, query.SortDirection, search);

        return crew.ListByShipAsync(shipCode, filter, query.ToPageRequest(), cancellationToken);
    }
}
