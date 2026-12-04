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

public sealed class CrewListItem
{
    public required string RankName { get; init; }

    public required string CrewMemberId { get; init; }

    public required string FirstName { get; init; }

    public required string LastName { get; init; }

    public required int Age { get; init; }

    public required string Nationality { get; init; }

    public required DateOnly SignOnDate { get; init; }

    /// <summary>The sign-on date as displayed and searched, for example 05 Apr 2025.</summary>
    public required string SignOnDateText { get; init; }

    /// <summary>Onboard or Relief Due.</summary>
    public required string Status { get; init; }
}

/// <summary>Search and ordering options. A null sort field orders by rank seniority.</summary>
public sealed record CrewListFilter(CrewSortField? SortBy, SortDirection SortDirection, string? Search);
