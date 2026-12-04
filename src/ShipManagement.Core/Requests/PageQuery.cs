using System.ComponentModel.DataAnnotations;
using ShipManagement.Core.Models;

namespace ShipManagement.Core.Requests;

public class PageQuery
{
    public const int DefaultPageSize = 20;
    public const int MaximumPageSize = 100;

    [Range(1, int.MaxValue)]
    public int PageNumber { get; init; } = 1;

    [Range(1, MaximumPageSize)]
    public int PageSize { get; init; } = DefaultPageSize;

    public PageRequest ToPageRequest() => new(PageNumber, PageSize);
}
