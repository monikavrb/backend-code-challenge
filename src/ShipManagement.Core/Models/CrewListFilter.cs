namespace ShipManagement.Core.Models;

public enum CrewSortField
{
    RankName,
    CrewMemberId,
    FirstName,
    LastName,
    Age,
    Nationality,
    SignOnDate,
    Status,
}

public enum SortDirection
{
    Asc,
    Desc,
}

/// <summary>Search and ordering options. A null sort field orders by rank seniority.</summary>
public sealed record CrewListFilter(CrewSortField? SortBy, SortDirection SortDirection, string? Search);
