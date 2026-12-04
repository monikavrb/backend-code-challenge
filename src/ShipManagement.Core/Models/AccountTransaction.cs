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
}

/// <summary>The values a transaction is created or corrected with.</summary>
public sealed record AccountTransactionInput(string AccountNumber, DateOnly Period, decimal Value);
