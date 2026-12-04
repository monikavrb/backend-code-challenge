using System.ComponentModel.DataAnnotations;
using ShipManagement.Core.Models;
using ShipManagement.Core.Validation;

namespace ShipManagement.Core.Requests;

public sealed class CreateUserRequest
{
    /// <summary>Letters, accented ones included, and spaces only.</summary>
    [Required]
    [StringLength(100)]
    [PersonName]
    public string? Name { get; init; }

    /// <summary>Id of an existing role, as listed by GET /api/v1/roles.</summary>
    [Required]
    [Range(1, byte.MaxValue)]
    public int? RoleId { get; init; }
}

public sealed class CreateShipRequest
{
    [Required]
    [ShipCode]
    public string? Code { get; init; }

    [Required]
    [StringLength(100)]
    public string? Name { get; init; }

    /// <summary>Start month followed by end month, for example 0112 or 0403.</summary>
    [Required]
    [FiscalYearCode]
    public string? FiscalYear { get; init; }

    [EnumDataType(typeof(ShipStatus))]
    public ShipStatus Status { get; init; } = ShipStatus.Active;
}

public class PageQuery
{
    public const int DefaultPageSize = 20;
    public const int MaximumPageSize = 100;

    [Range(1, int.MaxValue)]
    public int PageNumber { get; init; } = 1;

    [Range(1, MaximumPageSize)]
    public int PageSize { get; init; } = DefaultPageSize;

    public PageRequest ToPageRequest() => new(PageNumber, PageSize);
}

public sealed class ShipListQuery : PageQuery
{
    /// <summary>Ships of every status are returned unless Active or Inactive is requested.</summary>
    [EnumDataType(typeof(ShipStatusFilter))]
    public ShipStatusFilter Status { get; init; } = ShipStatusFilter.All;
}

public sealed class CrewListQuery : PageQuery
{
    /// <summary>Column to sort by. Rank seniority is used when omitted.</summary>
    [EnumDataType(typeof(CrewSortField))]
    public CrewSortField? SortBy { get; init; }

    [EnumDataType(typeof(SortDirection))]
    public SortDirection SortDirection { get; init; } = SortDirection.Asc;

    /// <summary>Text to find in any column except Status. Dates match partially, for example 05 Apr.</summary>
    [StringLength(100)]
    public string? Search { get; init; }
}

public sealed class FinancialReportQuery
{
    /// <summary>Accounting period as yyyy-MM.</summary>
    [Required]
    [AccountPeriod]
    public string? Period { get; init; }
}

public sealed class SetBudgetRequest
{
    /// <summary>Budget for the month: zero or more, with at most two decimal places.</summary>
    [Required]
    [Amount]
    public decimal? Value { get; init; }
}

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

    public AccountTransactionInput ToInput() =>
        new(AccountNumber!, AccountPeriod.Parse(Period!), Value!.Value, OptionalText.Clean(Reference), OptionalText.Clean(Description));
}

/// <summary>Filters for listing budgets or account transactions. All are optional.</summary>
public class PostingListQuery : PageQuery
{
    /// <summary>Only this accounting period, yyyy-MM.</summary>
    [AccountPeriod]
    public string? Period { get; init; }

    /// <summary>Only this account.</summary>
    [AccountNumber]
    public string? AccountNumber { get; init; }

    /// <summary>The period as the first day of its month, or null when no period is given.</summary>
    /// <remarks>
    /// A method, not a property: model validation reads every property, and this one would
    /// throw on an invalid period before the validation error could be reported.
    /// </remarks>
    public DateOnly? ToPeriodStart() => Period is null ? null : AccountPeriod.Parse(Period);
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

internal static class OptionalText
{
    /// <summary>Trims the text; blank text means none was given.</summary>
    public static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
