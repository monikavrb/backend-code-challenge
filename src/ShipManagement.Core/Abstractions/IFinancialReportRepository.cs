using ShipManagement.Core.Responses;

namespace ShipManagement.Core.Abstractions;

public interface IFinancialReportRepository
{
    Task<FinancialReportResponse> GetDetailAsync(string shipCode, DateOnly period, CancellationToken cancellationToken);

    Task<FinancialReportResponse> GetSummaryAsync(string shipCode, DateOnly period, CancellationToken cancellationToken);
}
