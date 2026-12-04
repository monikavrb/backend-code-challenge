namespace ShipManagement.Core.Responses;

/// <summary>
/// Budget against actual for one ship and accounting period, and for the fiscal year to date.
/// For the overall figures use totals, not the sum of the lines: the lines nest, since a
/// parent line already includes the lines below it.
/// </summary>
/// <remarks>
/// Amounts: null means nothing was recorded; 0 means zero was recorded.
/// <para>
/// Variance is actual minus budget. Every account is an expense, so a positive variance
/// means spending above budget (unfavourable) and a negative one spending below budget.
/// </para>
/// </remarks>
public sealed class FinancialReportResponse
{
    public required string ShipCode { get; init; }

    public required string ShipName { get; init; }

    public required string FiscalYearCode { get; init; }

    /// <summary>Selected accounting period, yyyy-MM.</summary>
    public required string Period { get; init; }

    /// <summary>First period of the year-to-date range, yyyy-MM.</summary>
    public required string YtdFrom { get; init; }

    /// <summary>
    /// The report totals: the root accounts added up. Use these rather than adding up the
    /// lines, which nest: a parent line already includes the lines below it.
    /// </summary>
    public required FinancialReportFigures Totals { get; init; }

    public required IReadOnlyList<FinancialReportLine> Lines { get; init; }
}

/// <summary>
/// Budget against actual for the period and the fiscal year to date. A null amount means
/// there is no data; zero means zero was recorded.
/// </summary>
public class FinancialReportFigures
{
    public decimal? PeriodActual { get; init; }

    public decimal? PeriodBudget { get; init; }

    /// <summary>
    /// Actual minus budget. Positive means spending above budget (unfavourable), negative
    /// means below budget. A missing side counts as 0; null only when both are missing.
    /// </summary>
    public decimal? PeriodVariance { get; init; }

    /// <summary>
    /// The variance as a percentage of the budget: 4.545454 means 4.545454 %. Not rounded;
    /// it has up to six decimal places, and rounding for display is up to the client.
    /// Null when there is no budget or the budget is 0.
    /// </summary>
    public decimal? PeriodVariancePercent { get; init; }

    public decimal? YtdActual { get; init; }

    public decimal? YtdBudget { get; init; }

    /// <summary>Year-to-date actual minus budget, with the same sign and null rules as the period variance.</summary>
    public decimal? YtdVariance { get; init; }

    /// <summary>The year-to-date variance as a percentage of the year-to-date budget, as for the period.</summary>
    public decimal? YtdVariancePercent { get; init; }
}

/// <summary>A report row: one account with its figures.</summary>
public sealed class FinancialReportLine : FinancialReportFigures
{
    public required string AccountDescription { get; init; }

    public required string AccountNumber { get; init; }

    /// <summary>Parent or Child.</summary>
    public required string AccountType { get; init; }

    public string? ParentAccountNumber { get; init; }

    /// <summary>Depth in the chart of accounts; 1 is a root account.</summary>
    public required int AccountLevel { get; init; }
}
