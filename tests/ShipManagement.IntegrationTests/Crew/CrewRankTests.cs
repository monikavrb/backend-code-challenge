using System.Data;
using Dapper;
using ShipManagement.Core.Responses;
using ShipManagement.IntegrationTests.Support;

namespace ShipManagement.IntegrationTests.Crew;

/// <summary>A contract's rank and a person's current rank are separate and may differ.</summary>
public class CrewRankTests(DatabaseFixture database)
{
    private const string SignOn = "2025-04-05";
    private const string EndOfContract = "2025-12-05";

    [Fact]
    public async Task Crew_list_shows_the_rank_served_on_the_contract()
    {
        var ship = await database.AddShipAsync();
        await database.AddCrewAsync(ship, SignOn, EndOfContract, rank: "Second Officer", currentRank: "Master");

        Assert.Equal("Second Officer", Assert.Single(await ListAsync(ship)).RankName);
    }

    [Fact]
    public async Task Crew_list_sorts_by_the_rank_served_on_the_contract()
    {
        var ship = await database.AddShipAsync();
        await database.AddCrewAsync(ship, SignOn, EndOfContract, rank: "Oiler", currentRank: "Master", firstName: "Junior");
        await database.AddCrewAsync(ship, SignOn, EndOfContract, rank: "Chief Officer", currentRank: "Cadet", firstName: "Senior");

        Assert.Equal(["Senior", "Junior"], (await ListAsync(ship)).Select(member => member.FirstName));
        Assert.Equal(["Senior", "Junior"], (await ListAsync(ship, sortBy: "RankName")).Select(member => member.FirstName));
    }

    [Fact]
    public async Task Crew_list_searches_the_rank_served_on_the_contract()
    {
        var ship = await database.AddShipAsync();
        await database.AddCrewAsync(ship, SignOn, EndOfContract, rank: "Second Officer", currentRank: "Master");

        Assert.Single(await ListAsync(ship, search: "Second Officer"));
        Assert.Empty(await ListAsync(ship, search: "Master"));
    }

    [Fact]
    public async Task A_promotion_leaves_every_contract_unchanged()
    {
        var ship = await database.AddShipAsync();
        var crewMemberId = await database.AddCrewAsync(ship, SignOn, EndOfContract, rank: "Cadet");
        await database.ExecuteAsync(
            """
            INSERT INTO dbo.CrewServiceHistory (CrewMemberId, RankId, ShipCode, SignOnDate, SignOffDate, EndOfContractDate)
            SELECT @crewMemberId, RankId, @ship, '2023-01-01', '2023-06-30', '2023-06-30'
            FROM dbo.Ranks WHERE RankName = N'Cadet';

            UPDATE dbo.CrewMembers
            SET CurrentRankId = (SELECT RankId FROM dbo.Ranks WHERE RankName = N'Third Officer')
            WHERE CrewMemberId = @crewMemberId;
            """,
            new { crewMemberId, ship });

        var served = await database.QueryAsync<string>(
            """
            SELECT ranks.RankName
            FROM dbo.CrewServiceHistory AS service
            INNER JOIN dbo.Ranks AS ranks ON ranks.RankId = service.RankId
            WHERE service.CrewMemberId = @crewMemberId;
            """,
            new { crewMemberId });

        Assert.Equal(["Cadet", "Cadet"], served);
        Assert.Equal("Cadet", Assert.Single(await ListAsync(ship)).RankName);
    }

    private async Task<IReadOnlyList<CrewListItemResponse>> ListAsync(string ship, string? sortBy = null, string? search = null)
    {
        var parameters = new DynamicParameters(new
        {
            ShipCode = ship,
            SortBy = sortBy,
            Search = search,
            AsOfDate = "2025-08-01",
        });
        parameters.Add("TotalCount", dbType: DbType.Int32, direction: ParameterDirection.Output);

        await using var connection = await database.OpenAsync();
        return (await connection.QueryAsync<CrewListItemResponse>(
            "api.Crew_ListByShip", parameters, commandType: CommandType.StoredProcedure)).AsList();
    }
}
