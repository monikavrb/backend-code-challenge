namespace ShipManagement.Core.Models;

/// <summary>Optional filters for listing a ship's transactions. Null means no filter.</summary>
/// <param name="Period">Only this month, as its first day.</param>
/// <param name="AccountNumber">Only this account.</param>
/// <param name="Reference">Only this reference, trimmed. Null lists transactions with any reference or none.</param>
public sealed record AccountTransactionListFilter(DateOnly? Period, string? AccountNumber, string? Reference);
