using System.ComponentModel.DataAnnotations;
using ShipManagement.Core.Models;
using ShipManagement.Core.Validation;

namespace ShipManagement.Core.Requests;

/// <summary>A new transaction, or every value of a corrected one.</summary>
public sealed class AccountTransactionRequest
{
    /// <summary>A child account, for example 7120000.</summary>
    [Required]
    [AccountNumber]
    public string? AccountNumber { get; init; }

    /// <summary>Accounting period as yyyy-MM.</summary>
    [Required]
    [AccountPeriod]
    public string? Period { get; init; }

    /// <summary>Actual amount: zero or more, with at most two decimal places.</summary>
    [Required]
    [Amount]
    public decimal? Value { get; init; }

    /// <summary>
    /// Optional, for example an invoice number; up to 50 characters. On a correction, leaving
    /// it out clears it.
    /// </summary>
    [StringLength(50)]
    public string? Reference { get; init; }

    /// <summary>Optional free text; up to 200 characters. On a correction, leaving it out clears it.</summary>
    [StringLength(200)]
    public string? Description { get; init; }

    public AccountTransactionInput ToInput() => new()
    {
        AccountNumber = AccountNumber!,
        Period = AccountPeriod.Parse(Period!),
        Value = Value!.Value,
        Reference = OptionalText.Clean(Reference),
        Description = OptionalText.Clean(Description),
    };
}

public sealed class AccountTransactionListQuery : PostingListQuery
{
    /// <summary>
    /// Only transactions with this reference. Matches the whole reference, ignoring case, so
    /// every part of an invoice split over several accounts is listed.
    /// </summary>
    [StringLength(50)]
    public string? Reference { get; init; }

    /// <summary>The reference to filter by, trimmed, or null when none is given.</summary>
    public string? ToReferenceFilter() => OptionalText.Clean(Reference);
}
