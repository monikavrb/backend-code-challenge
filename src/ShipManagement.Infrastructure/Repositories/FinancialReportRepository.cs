using ShipManagement.Core.Abstractions;
using ShipManagement.Core.Models;
using ShipManagement.Core.Validation;
using ShipManagement.Infrastructure.Data;

namespace ShipManagement.Infrastructure.Repositories;

public sealed class FinancialReportRepository(StoredProcedureExecutor database) : IFinancialReportRepository
{
    public Task<FinancialReport> GetDetailAsync(
        string shipCode, DateOnly period, CancellationToken cancellationToken) =>
        GetAsync("api.FinancialReport_GetDetail", shipCode, period, cancellationToken);

    public Task<FinancialReport> GetSummaryAsync(
        string shipCode, DateOnly period, CancellationToken cancellationToken) =>
        GetAsync("api.FinancialReport_GetSummary", shipCode, period, cancellationToken);

    private async Task<FinancialReport> GetAsync(
        string procedure, string shipCode, DateOnly period, CancellationToken cancellationToken)
    {
        var (header, lines) = await database.QueryHeaderAndRowsAsync<ReportHeader, FinancialReportLine>(
            procedure, new { ShipCode = shipCode, AccountPeriod = period }, cancellationToken);

        return new FinancialReport
        {
            ShipCode = header.ShipCode,
            ShipName = header.ShipName,
            FiscalYearCode = header.FiscalYearCode,
            Period = AccountPeriod.ToText(header.AccountPeriod),
            YtdFrom = AccountPeriod.ToText(header.FiscalYearStart),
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
    }
}
