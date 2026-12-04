using Microsoft.Extensions.Logging;
using ShipManagement.Core.Abstractions;
using ShipManagement.Core.Requests;
using ShipManagement.Core.Responses;
using ShipManagement.Core.Validation;

namespace ShipManagement.Core.Services;

public sealed partial class FinancialReportService(
    IFinancialReportRepository reports,
    ILogger<FinancialReportService> logger)
{
    public async Task<FinancialReportResponse> GetDetailAsync(
        string shipCode, FinancialReportQuery query, CancellationToken cancellationToken)
    {
        var report = await reports.GetDetailAsync(shipCode, AccountPeriod.Parse(query.Period!), cancellationToken);
        LogReportProduced("detail", report.ShipCode, report.Period, report.Lines.Count);
        return report;
    }

    public async Task<FinancialReportResponse> GetSummaryAsync(
        string shipCode, FinancialReportQuery query, CancellationToken cancellationToken)
    {
        var report = await reports.GetSummaryAsync(shipCode, AccountPeriod.Parse(query.Period!), cancellationToken);
        LogReportProduced("summary", report.ShipCode, report.Period, report.Lines.Count);
        return report;
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Produced {ReportType} report for ship {ShipCode}, period {Period}, {LineCount} lines")]
    private partial void LogReportProduced(string reportType, string shipCode, string period, int lineCount);
}
