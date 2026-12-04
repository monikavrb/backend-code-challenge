using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;
using ShipManagement.Core.Models;
using ShipManagement.Core.Responses;
using ShipManagement.IntegrationTests.Support;

namespace ShipManagement.IntegrationTests.Crew;

public class CrewListTests(DatabaseFixture database) : IAsyncLifetime
{
    private const string AsOf = "2025-08-01";

    private string _ship = string.Empty;

    public async ValueTask InitializeAsync()
    {
        _ship = await database.AddShipAsync();

        // Listed
        await database.AddCrewAsync(_ship, "2025-04-05", "2025-12-05", rank: "Master", firstName: "Soka", lastName: "Philip", birthDate: "1980-07-30", nationality: "Greek");
        await database.AddCrewAsync(_ship, "2025-04-04", "2025-12-04", rank: "Chief Engineer", firstName: "Masteros", lastName: "Philip", birthDate: "1981-07-30", nationality: "Greek");
        await database.AddCrewAsync(_ship, "2025-04-08", "2025-07-15", rank: "Chief Officer", firstName: "John", lastName: "Masterbear", birthDate: "1975-03-12", nationality: "Polish");
        await database.AddCrewAsync(_ship, "2025-05-05", "2025-12-05", rank: "Cadet", firstName: "Bob", lastName: "Marley", birthDate: "1998-02-06", nationality: "Mexican");
        await database.AddCrewAsync(_ship, "2024-12-08", "2025-06-01", rank: "Oiler", firstName: "Zoe", lastName: "Chena", birthDate: "1995-04-23", nationality: "Mexican");
        await database.AddCrewAsync(_ship, "2025-06-20", "2026-01-01", rank: "Oiler", firstName: "50%_[x]", lastName: "Oddname", birthDate: "1991-01-01", nationality: "Indian");

        // Not listed: planned, signed off, and signed off while overdue
        await database.AddCrewAsync(_ship, "2025-08-02", "2026-01-01", firstName: "Planned");
        await database.AddCrewAsync(_ship, "2025-01-01", "2025-06-30", signOff: "2025-06-30", firstName: "SignedOff");
        await database.AddCrewAsync(_ship, "2024-01-01", "2024-06-30", signOff: "2025-07-30", firstName: "SignedOff");

        // Another ship's crew must never appear
        await database.AddCrewAsync(await database.AddShipAsync(), "2025-04-05", "2025-12-05", firstName: "Elsewhere");
    }

    public ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        return ValueTask.CompletedTask;
    }

    [Fact]
    public async Task Only_onboard_and_relief_due_crew_are_listed_by_seniority()
    {
        var (crew, total) = await ListAsync();

        Assert.Equal(6, total);
        Assert.Equal(["Master", "Chief Engineer", "Chief Officer", "Cadet", "Oiler", "Oiler"], crew.Select(c => c.RankName));
        Assert.Equal(
            ["Onboard", "Onboard", "Onboard", "Onboard", "Relief Due", "Onboard"],
            crew.Select(c => c.Status));
    }

    [Fact]
    public async Task Columns_match_the_example_in_the_brief()
    {
        var (crew, _) = await ListAsync();
        var master = crew[0];

        Assert.Equal("Soka", master.FirstName);
        Assert.Equal("Philip", master.LastName);
        Assert.Equal(45, master.Age);
        Assert.Equal("Greek", master.Nationality);
        Assert.Equal(new DateOnly(2025, 4, 5), master.SignOnDate);
        Assert.Equal("05 Apr 2025", master.SignOnDateText);
    }

    public static TheoryData<string, string> SortOptions
    {
        get
        {
            var options = new TheoryData<string, string>();

            foreach (var column in Enum.GetNames<CrewSortField>())
            {
                options.Add(column, "ASC");
                options.Add(column, "DESC");
            }

            return options;
        }
    }

    [Theory]
    [MemberData(nameof(SortOptions))]
    public async Task Every_column_sorts_in_both_directions(string sortBy, string direction)
    {
        var (crew, _) = await ListAsync(sortBy: sortBy, direction: direction);

        var keys = crew.Select(member => SortKey(member, sortBy)).ToList();
        var expected = keys.Order(StringComparer.OrdinalIgnoreCase).ToList();

        if (direction == "DESC")
        {
            expected.Reverse();
        }

        Assert.Equal(6, keys.Count);
        Assert.True(keys.Distinct().Count() > 1, "The test data must be able to detect a wrong order.");
        Assert.Equal(expected, keys);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    [InlineData(100)]
    public async Task Pages_cover_every_row_exactly_once(int pageSize)
    {
        var (all, total) = await ListAsync(sortBy: "Nationality");
        var paged = new List<string>();

        for (var page = 1; page <= Math.Ceiling(total / (double)pageSize); page++)
        {
            var (crew, pageTotal) = await ListAsync(page, pageSize, "Nationality");
            Assert.Equal(total, pageTotal);
            paged.AddRange(crew.Select(member => member.CrewMemberId));
        }

        Assert.Equal(all.Select(member => member.CrewMemberId), paged);
    }

    [Theory]
    [InlineData(7, 1)]
    [InlineData(int.MaxValue, 100)]
    public async Task A_page_past_the_end_is_empty_but_keeps_the_total(int page, int pageSize)
    {
        var (crew, total) = await ListAsync(page, pageSize);

        Assert.Empty(crew);
        Assert.Equal(6, total);
    }

    [Theory]
    [InlineData("05 Apr", new[] { "Soka" })]
    [InlineData("Apr", new[] { "Soka", "Masteros", "John" })]
    [InlineData("apr 2025", new[] { "Soka", "Masteros", "John" })]
    [InlineData("2024", new[] { "Zoe" })]
    [InlineData("2025-04-05", new[] { "Soka" })]
    [InlineData("chief", new[] { "Masteros", "John" })]
    [InlineData("soka", new[] { "Soka" })]
    [InlineData("ARLE", new[] { "Bob" })]
    [InlineData("master", new[] { "Soka", "Masteros", "John" })]
    [InlineData("Mexican", new[] { "Bob", "Zoe" })]
    [InlineData("45", new[] { "Soka" })]
    [InlineData("  soka  ", new[] { "Soka" })]
    public async Task Search_matches_every_column_except_status(string search, string[] expected)
    {
        var (crew, total) = await ListAsync(search: search);

        // Generated crew IDs contain digits, so ID matches are ignored for the numeric search.
        var names = crew.Where(member => !member.CrewMemberId.Contains(search.Trim())).Select(member => member.FirstName);
        Assert.Equal(expected, names);
        Assert.Equal(crew.Count, total);
    }

    [Fact]
    public async Task Search_matches_the_crew_member_id()
    {
        var (all, _) = await ListAsync();
        var (found, _) = await ListAsync(search: all[2].CrewMemberId.ToLowerInvariant());

        Assert.Equal(all[2].CrewMemberId, Assert.Single(found).CrewMemberId);
    }

    [Theory]
    [InlineData("Onboard")]
    [InlineData("Relief Due")]
    [InlineData("Relief")]
    public async Task Search_does_not_match_status(string search)
    {
        var (crew, total) = await ListAsync(search: search);

        Assert.Empty(crew);
        Assert.Equal(0, total);
    }

    [Theory]
    [InlineData("%")]
    [InlineData("_")]
    [InlineData("[x]")]
    [InlineData("50%_[")]
    public async Task Wildcards_are_matched_literally(string search)
    {
        var (crew, _) = await ListAsync(search: search);

        Assert.Equal("Oddname", Assert.Single(crew).LastName);
    }

    [Theory]
    [InlineData("' OR 1=1 --")]
    [InlineData("'; DROP TABLE dbo.CrewServiceHistory; --")]
    [InlineData("\\")]
    [InlineData("[a-z]")]
    public async Task Injection_text_is_only_text(string search)
    {
        var (crew, _) = await ListAsync(search: search);

        Assert.Empty(crew);
        Assert.NotNull(await database.ScalarAsync<int?>("SELECT OBJECT_ID('dbo.CrewServiceHistory');"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Blank_search_returns_everyone(string? search) =>
        Assert.Equal(6, (await ListAsync(search: search)).Total);

    [Theory]
    [InlineData("Salary", "ASC")]
    [InlineData("FirstName; DROP TABLE dbo.Users", "ASC")]
    [InlineData("FirstName", "DESC; DROP TABLE dbo.Users")]
    [InlineData("FirstName", "sideways")]
    public async Task Unsupported_sorting_is_rejected(string sortBy, string direction)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => ListAsync(sortBy: sortBy, direction: direction));

        Assert.Equal(50400, exception.Number);
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(-1, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public async Task Invalid_paging_is_rejected(int page, int pageSize)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => ListAsync(page, pageSize));

        Assert.Equal(50400, exception.Number);
    }

    [Fact]
    public async Task Unknown_and_inactive_ships_are_rejected()
    {
        _ship = "NOSUCHSHIP";
        Assert.Equal(50404, (await Assert.ThrowsAsync<SqlException>(() => ListAsync())).Number);

        _ship = await database.AddShipAsync(status: "Inactive");
        Assert.Equal(50409, (await Assert.ThrowsAsync<SqlException>(() => ListAsync())).Number);
    }

    [Fact]
    public async Task Today_is_used_when_no_date_is_given()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var ship = await database.AddShipAsync();
        await database.AddCrewAsync(ship, $"{today.AddDays(-10):yyyy-MM-dd}", $"{today.AddDays(90):yyyy-MM-dd}", firstName: "Now");
        await database.AddCrewAsync(ship, $"{today.AddDays(10):yyyy-MM-dd}", $"{today.AddDays(90):yyyy-MM-dd}", firstName: "Later");
        _ship = ship;

        var (crew, _) = await ListAsync(asOf: null);

        Assert.Equal("Now", Assert.Single(crew).FirstName);
    }

    private static string SortKey(CrewListItemResponse member, string field) => field switch
    {
        nameof(CrewSortField.RankName) => member.RankName,
        nameof(CrewSortField.CrewMemberId) => member.CrewMemberId,
        nameof(CrewSortField.FirstName) => member.FirstName,
        nameof(CrewSortField.LastName) => member.LastName,
        nameof(CrewSortField.Age) => member.Age.ToString("D3"),
        nameof(CrewSortField.Nationality) => member.Nationality,
        nameof(CrewSortField.SignOnDate) => member.SignOnDate.ToString("yyyy-MM-dd"),
        nameof(CrewSortField.Status) => member.Status,
        _ => throw new ArgumentOutOfRangeException(nameof(field)),
    };

    private async Task<(IReadOnlyList<CrewListItemResponse> Crew, int Total)> ListAsync(
        int page = 1, int pageSize = 100, string? sortBy = null, string direction = "ASC", string? search = null, string? asOf = AsOf)
    {
        var parameters = new DynamicParameters(new
        {
            ShipCode = _ship,
            PageNumber = page,
            PageSize = pageSize,
            SortBy = sortBy,
            SortDirection = direction,
            Search = search,
            AsOfDate = asOf,
        });
        parameters.Add("TotalCount", dbType: DbType.Int32, direction: ParameterDirection.Output);

        await using var connection = await database.OpenAsync();
        var crew = await connection.QueryAsync<CrewListItemResponse>(
            "api.Crew_ListByShip", parameters, commandType: CommandType.StoredProcedure);

        return (crew.AsList(), parameters.Get<int>("TotalCount"));
    }
}
