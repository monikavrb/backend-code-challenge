namespace ShipManagement.Core.Models;

/// <summary>Optional filters for listing a ship's budgets. Null means no filter.</summary>
/// <param name="Period">Only this month, as its first day.</param>
/// <param name="AccountNumber">Only this account.</param>
public sealed record BudgetListFilter(DateOnly? Period, string? AccountNumber);
