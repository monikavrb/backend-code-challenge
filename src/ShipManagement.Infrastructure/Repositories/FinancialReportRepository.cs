using ShipManagement.Core.Abstractions;
using ShipManagement.Core.Responses;
using ShipManagement.Core.Validation;
using ShipManagement.Infrastructure.Data;

namespace ShipManagement.Infrastructure.Repositories;

public sealed class FinancialReportRepository(StoredProcedureExecutor database) : IFinancialReportRepository
{
    public Task<FinancialReportResponse> GetDetailAsync(
        string shipCode, DateOnly period, CancellationToken cancellationToken) =>
        GetAsync(StoredProcedures.FinancialReport.GetDetail, shipCode, period, cancellationToken);

    public Task<FinancialReportResponse> GetSummaryAsync(
        string shipCode, DateOnly period, CancellationToken cancellationToken) =>
        GetAsync(StoredProcedures.FinancialReport.GetSummary, shipCode, period, cancellationToken);

    private async Task<FinancialReportResponse> GetAsync(
        string procedure, string shipCode, DateOnly period, CancellationToken cancellationToken)
    {
        var (header, lines) = await database.QueryHeaderAndRowsAsync<ReportHeader, FinancialReportLine>(
            procedure, new { ShipCode = shipCode, AccountPeriod = period }, cancellationToken);

        return new FinancialReportResponse
        {
            ShipCode = header.ShipCode,
            ShipName = header.ShipName,
            FiscalYearCode = header.FiscalYearCode,
            Period = AccountPeriod.ToText(header.AccountPeriod),
            YtdFrom = AccountPeriod.ToText(header.FiscalYearStart),
            Totals = new FinancialReportFigures
            {
                PeriodActual = header.TotalPeriodActual,
                PeriodBudget = header.TotalPeriodBudget,
                PeriodVariance = header.TotalPeriodVariance,
                PeriodVariancePercent = header.TotalPeriodVariancePercent,
                YtdActual = header.TotalYtdActual,
                YtdBudget = header.TotalYtdBudget,
                YtdVariance = header.TotalYtdVariance,
                YtdVariancePercent = header.TotalYtdVariancePercent,
            },
            Lines = lines,
        };
    }

    private sealed class ReportHeader
    {
        public required string ShipCode { get; init; }

        public required string ShipName { get; init; }

        public required string FiscalYearCode { get; init; }

        public required DateOnly AccountPeriod { get; init; }

        public required DateOnly FiscalYearStart { get; init; }

        public decimal? TotalPeriodActual { get; init; }

        public decimal? TotalPeriodBudget { get; init; }

        public decimal? TotalPeriodVariance { get; init; }

        public decimal? TotalPeriodVariancePercent { get; init; }

        public decimal? TotalYtdActual { get; init; }

        public decimal? TotalYtdBudget { get; init; }

        public decimal? TotalYtdVariance { get; init; }

        public decimal? TotalYtdVariancePercent { get; init; }
    }
}
