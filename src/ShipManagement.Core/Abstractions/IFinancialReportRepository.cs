using ShipManagement.Core.Models;

namespace ShipManagement.Core.Abstractions;

public interface IFinancialReportRepository
{
    Task<FinancialReport> GetDetailAsync(string shipCode, DateOnly period, CancellationToken cancellationToken);

    Task<FinancialReport> GetSummaryAsync(string shipCode, DateOnly period, CancellationToken cancellationToken);
}
