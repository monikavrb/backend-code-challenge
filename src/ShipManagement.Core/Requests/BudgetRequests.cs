using System.ComponentModel.DataAnnotations;
using ShipManagement.Core.Validation;

namespace ShipManagement.Core.Requests;

public sealed class SetBudgetRequest
{
    /// <summary>Budget for the month: zero or more, with at most two decimal places.</summary>
    [Required]
    [Amount]
    public decimal? Value { get; init; }
}
