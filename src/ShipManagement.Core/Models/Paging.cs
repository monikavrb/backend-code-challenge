namespace ShipManagement.Core.Models;

/// <summary>One page of results with the total number of matching items.</summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int PageNumber, int PageSize, int TotalCount)
{
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
}

/// <summary>A validated page request.</summary>
public readonly record struct PageRequest(int PageNumber, int PageSize);
