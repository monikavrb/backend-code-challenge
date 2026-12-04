namespace ShipManagement.Core.Models;

/// <summary>The budget a ship has for one child account and month.</summary>
public sealed class Budget
{
    public required string ShipCode { get; init; }

    public required string AccountNumber { get; init; }

    /// <summary>Accounting period, yyyy-MM.</summary>
    public required string Period { get; init; }

    public required decimal Value { get; init; }
}

/// <param name="Created">True when the budget is new, false when an existing one was replaced or kept.</param>
public sealed record BudgetSetResult(Budget Budget, bool Created);
