using System.ComponentModel.DataAnnotations;
using ShipManagement.Core.Models;
using ShipManagement.Core.Validation;

namespace ShipManagement.Core.Requests;

public sealed class CreateShipRequest
{
    [Required]
    [ShipCode]
    public string? Code { get; init; }

    [Required]
    [StringLength(100)]
    public string? Name { get; init; }

    /// <summary>Start month followed by end month, for example 0112 or 0403.</summary>
    [Required]
    [FiscalYearCode]
    public string? FiscalYear { get; init; }

    [EnumDataType(typeof(ShipStatus))]
    public ShipStatus Status { get; init; } = ShipStatus.Active;
}

public sealed class ShipListQuery : PageQuery
{
    /// <summary>Ships of every status are returned unless Active or Inactive is requested.</summary>
    [EnumDataType(typeof(ShipStatusFilter))]
    public ShipStatusFilter Status { get; init; } = ShipStatusFilter.All;
}
