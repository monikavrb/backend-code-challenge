using ShipManagement.Core.Abstractions;
using ShipManagement.Core.Models;
using ShipManagement.Infrastructure.Data;

namespace ShipManagement.Infrastructure.Repositories;

public sealed class ShipRepository(StoredProcedureExecutor database) : IShipRepository
{
    public Task<Ship> CreateAsync(Ship ship, CancellationToken cancellationToken) =>
        database.QuerySingleAsync<Ship>(
            "api.Ship_Create",
            new
            {
                ship.ShipCode,
                ship.ShipName,
                ship.FiscalYearCode,
                Status = ship.Status.ToString(),
            },
            cancellationToken);

    public Task<Ship> GetByCodeAsync(string shipCode, CancellationToken cancellationToken) =>
        database.QuerySingleAsync<Ship>("api.Ship_GetByCode", new { ShipCode = shipCode }, cancellationToken);

    public Task<PagedResult<Ship>> ListAsync(
        ShipStatus? status, PageRequest page, CancellationToken cancellationToken) =>
        database.QueryPageAsync<Ship>("api.Ship_List", new { Status = status?.ToString() }, page, cancellationToken);
}
