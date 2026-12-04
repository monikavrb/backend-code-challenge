namespace ShipManagement.Core.Models;

/// <summary>The values a transaction is created or corrected with.</summary>
public sealed record AccountTransactionInput
{
    public required string AccountNumber { get; init; }

    /// <summary>The first day of the accounting month.</summary>
    public required DateOnly Period { get; init; }

    public required decimal Value { get; init; }

    /// <summary>Trimmed; null when none was given.</summary>
    public string? Reference { get; init; }

    /// <summary>Trimmed; null when none was given.</summary>
    public string? Description { get; init; }
}
