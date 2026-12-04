using ShipManagement.Core.Models;

namespace ShipManagement.Core.Responses;

public sealed class ShipResponse
{
    public required string ShipCode { get; init; }

    public required string ShipName { get; init; }

    /// <summary>Start month followed by end month, for example 0403 for April to March.</summary>
    public required string FiscalYearCode { get; init; }

    public required ShipStatus Status { get; init; }
}
