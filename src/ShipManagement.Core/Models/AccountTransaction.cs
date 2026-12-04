namespace ShipManagement.Core.Models;

/// <summary>
/// One actual amount posted to a child account. A month may hold several transactions for the
/// same account; the reports add them up.
/// </summary>
public sealed class AccountTransaction
{
    public required long TransactionId { get; init; }

    public required string ShipCode { get; init; }

    public required string AccountNumber { get; init; }

    /// <summary>Accounting period, yyyy-MM.</summary>
    public required string Period { get; init; }

    public required decimal Value { get; init; }

    /// <summary>Optional, for example an invoice number. Not unique: one invoice may be split over several accounts.</summary>
    public string? Reference { get; init; }

    /// <summary>Optional free text.</summary>
    public string? Description { get; init; }
}

/// <summary>The values a transaction is created or corrected with.</summary>
/// <param name="Reference">Trimmed; null when none was given.</param>
/// <param name="Description">Trimmed; null when none was given.</param>
public sealed record AccountTransactionInput(
    string AccountNumber,
    DateOnly Period,
    decimal Value,
    string? Reference = null,
    string? Description = null);
