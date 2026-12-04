using Microsoft.Extensions.Logging;
using ShipManagement.Core.Abstractions;
using ShipManagement.Core.Models;
using ShipManagement.Core.Requests;
using ShipManagement.Core.Responses;

namespace ShipManagement.Core.Services;

public sealed partial class ShipService(IShipRepository ships, ILogger<ShipService> logger)
{
    public async Task<ShipResponse> CreateAsync(CreateShipRequest request, CancellationToken cancellationToken)
    {
        var ship = await ships.CreateAsync(
            new ShipInput
            {
                ShipCode = request.Code!.ToUpperInvariant(),
                ShipName = request.Name!.Trim(),
                FiscalYearCode = request.FiscalYear!,
                Status = request.Status,
            },
            cancellationToken);

        LogShipCreated(ship.ShipCode, ship.Status);
        return ship;
    }

    public Task<ShipResponse> GetByCodeAsync(string shipCode, CancellationToken cancellationToken) =>
        ships.GetByCodeAsync(shipCode, cancellationToken);

    public Task<PagedResult<ShipResponse>> ListAsync(ShipListQuery query, CancellationToken cancellationToken) =>
        ships.ListAsync(query.Status.ToStatus(), query.ToPageRequest(), cancellationToken);

    [LoggerMessage(Level = LogLevel.Information, Message = "Created ship {ShipCode} with status {Status}")]
    private partial void LogShipCreated(string shipCode, ShipStatus status);
}

public static class ShipStatusFilterExtensions
{
    /// <summary>Null means no filter.</summary>
    public static ShipStatus? ToStatus(this ShipStatusFilter filter) => filter switch
    {
        ShipStatusFilter.Active => ShipStatus.Active,
        ShipStatusFilter.Inactive => ShipStatus.Inactive,
        ShipStatusFilter.All => null,
        _ => throw new ArgumentOutOfRangeException(nameof(filter), filter, "Unknown ship status filter."),
    };
}
