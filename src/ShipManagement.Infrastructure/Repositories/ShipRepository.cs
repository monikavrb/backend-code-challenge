using ShipManagement.Core.Abstractions;
using ShipManagement.Core.Models;
using ShipManagement.Core.Responses;
using ShipManagement.Infrastructure.Data;

namespace ShipManagement.Infrastructure.Repositories;

public sealed class ShipRepository(StoredProcedureExecutor database) : IShipRepository
{
    public Task<ShipResponse> CreateAsync(ShipInput ship, CancellationToken cancellationToken) =>
        database.QuerySingleAsync<ShipResponse>(
            "api.Ship_Create",
            new
            {
                ship.ShipCode,
                ship.ShipName,
                ship.FiscalYearCode,
                Status = ship.Status.ToString(),
            },
            cancellationToken);

    public Task<ShipResponse> GetByCodeAsync(string shipCode, CancellationToken cancellationToken) =>
        database.QuerySingleAsync<ShipResponse>("api.Ship_GetByCode", new { ShipCode = shipCode }, cancellationToken);

    public Task<PagedResult<ShipResponse>> ListAsync(
        ShipStatus? status, PageRequest page, CancellationToken cancellationToken) =>
        database.QueryPageAsync<ShipResponse>(
            "api.Ship_List", new { Status = status?.ToString() }, page, cancellationToken);
}
