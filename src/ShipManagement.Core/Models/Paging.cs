namespace ShipManagement.Core.Models;

/// <summary>One page of results with the total number of matching items.</summary>
public sealed record PagedResult<T>
{
    public required IReadOnlyList<T> Items { get; init; }

    public required int PageNumber { get; init; }

    public required int PageSize { get; init; }

    public required int TotalCount { get; init; }

    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);

    /// <summary>The same page with every item converted.</summary>
    public PagedResult<TResult> Map<TResult>(Func<T, TResult> convert) => new()
    {
        Items = [.. Items.Select(convert)],
        PageNumber = PageNumber,
        PageSize = PageSize,
        TotalCount = TotalCount,
    };
}

/// <summary>A validated page request.</summary>
public readonly record struct PageRequest(int PageNumber, int PageSize);
