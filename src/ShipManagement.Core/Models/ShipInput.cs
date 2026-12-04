namespace ShipManagement.Core.Models;

/// <summary>The values a ship is created with.</summary>
public sealed record ShipInput
{
    /// <summary>Upper case.</summary>
    public required string ShipCode { get; init; }

    /// <summary>Trimmed.</summary>
    public required string ShipName { get; init; }

    public required string FiscalYearCode { get; init; }

    public required ShipStatus Status { get; init; }
}
