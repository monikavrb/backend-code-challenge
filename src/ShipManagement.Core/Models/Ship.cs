namespace ShipManagement.Core.Models;

public enum ShipStatus
{
    Active,
    Inactive,
}

public enum ShipStatusFilter
{
    Active,
    Inactive,
    All,
}

public sealed class Ship
{
    public required string ShipCode { get; init; }

    public required string ShipName { get; init; }

    /// <summary>Start month followed by end month, for example 0403 for April to March.</summary>
    public required string FiscalYearCode { get; init; }

    public required ShipStatus Status { get; init; }
}
