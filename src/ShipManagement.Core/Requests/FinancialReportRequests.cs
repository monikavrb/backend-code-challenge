using System.ComponentModel.DataAnnotations;
using ShipManagement.Core.Validation;

namespace ShipManagement.Core.Requests;

public sealed class FinancialReportQuery
{
    /// <summary>Accounting period as yyyy-MM.</summary>
    [Required]
    [AccountPeriod]
    public string? Period { get; init; }
}
