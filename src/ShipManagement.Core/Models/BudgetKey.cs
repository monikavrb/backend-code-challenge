namespace ShipManagement.Core.Models;

/// <summary>Identifies a budget: a ship has one per child account and month.</summary>
/// <param name="Period">The first day of the accounting month.</param>
public sealed record BudgetKey(string ShipCode, string AccountNumber, DateOnly Period);
