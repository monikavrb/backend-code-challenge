namespace ShipManagement.Core.Responses;

/// <summary>The budget a ship has for one child account and month.</summary>
public sealed class BudgetResponse
{
    public required string ShipCode { get; init; }

    public required string AccountNumber { get; init; }

    /// <summary>Accounting period, yyyy-MM.</summary>
    public required string Period { get; init; }

    public required decimal Value { get; init; }
}
