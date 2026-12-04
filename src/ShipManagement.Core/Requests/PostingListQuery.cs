using ShipManagement.Core.Validation;

namespace ShipManagement.Core.Requests;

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
