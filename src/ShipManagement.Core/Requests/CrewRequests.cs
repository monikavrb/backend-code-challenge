using System.ComponentModel.DataAnnotations;
using ShipManagement.Core.Models;

namespace ShipManagement.Core.Requests;

public sealed class CrewListQuery : PageQuery
{
    /// <summary>Column to sort by. Rank seniority is used when omitted.</summary>
    [EnumDataType(typeof(CrewSortField))]
    public CrewSortField? SortBy { get; init; }

    [EnumDataType(typeof(SortDirection))]
    public SortDirection SortDirection { get; init; } = SortDirection.Asc;

    /// <summary>Text to find in any column except Status. Dates match partially, for example 05 Apr.</summary>
    [StringLength(100)]
    public string? Search { get; init; }
}
