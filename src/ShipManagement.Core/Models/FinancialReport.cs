namespace ShipManagement.Core.Models;

public sealed class FinancialReport
{
    public required string ShipCode { get; init; }

    public required string ShipName { get; init; }

    public required string FiscalYearCode { get; init; }

    /// <summary>Selected accounting period, yyyy-MM.</summary>
    public required string Period { get; init; }

    /// <summary>First period of the year-to-date range, yyyy-MM.</summary>
    public required string YtdFrom { get; init; }

    public required IReadOnlyList<FinancialReportLine> Lines { get; init; }
}

/// <summary>
/// A report row. A null amount means there is no data; zero means zero was recorded.
/// </summary>
public sealed class FinancialReportLine
{
    public required string AccountDescription { get; init; }

    public required string AccountNumber { get; init; }

    /// <summary>Parent or Child.</summary>
    public required string AccountType { get; init; }

    public string? ParentAccountNumber { get; init; }

    /// <summary>Depth in the chart of accounts; 1 is a root account.</summary>
    public required int AccountLevel { get; init; }

    public decimal? PeriodActual { get; init; }

    public decimal? PeriodBudget { get; init; }

    public decimal? PeriodVariance { get; init; }

    public decimal? YtdActual { get; init; }

    public decimal? YtdBudget { get; init; }

    public decimal? YtdVariance { get; init; }
}
