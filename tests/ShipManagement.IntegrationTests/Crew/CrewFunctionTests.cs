using ShipManagement.IntegrationTests.Support;

namespace ShipManagement.IntegrationTests.Crew;

public class CrewFunctionTests(DatabaseFixture database)
{
    // As of 2025-08-01. 2025-07-02 is 30 days earlier, 2025-07-01 is 31.
    [Theory]
    [InlineData("2025-05-01", null, "2025-12-01", "Onboard")]
    [InlineData("2025-08-01", null, "2025-12-01", "Onboard")]
    [InlineData("2025-08-02", null, "2025-12-01", "Planned")]
    [InlineData("2025-05-01", null, "2025-08-01", "Onboard")]
    [InlineData("2025-05-01", null, "2025-07-31", "Onboard")]
    [InlineData("2025-05-01", null, "2025-07-02", "Onboard")]
    [InlineData("2025-05-01", null, "2025-07-01", "Relief Due")]
    [InlineData("2024-01-01", null, "2024-06-01", "Relief Due")]
    [InlineData("2025-05-01", "2025-07-15", "2025-12-01", "Signed Off")]
    [InlineData("2024-01-01", "2025-07-15", "2024-06-01", "Signed Off")]
    [InlineData("2025-05-01", "2025-08-15", "2025-12-01", "Signed Off")]
    public async Task Status_follows_the_service_dates(
        string signOn, string? signOff, string endOfContract, string expected)
    {
        var status = await database.ScalarAsync<string>(
            "SELECT dbo.fn_CrewServiceStatus(@signOn, @signOff, @endOfContract, '2025-08-01');",
            new { signOn, signOff, endOfContract });

        Assert.Equal(expected, status);
    }

    [Fact]
    public async Task A_person_without_a_contract_has_no_status()
    {
        var statuses = await database.QueryAsync<string?>(
            """
            SELECT dbo.fn_CrewServiceStatus(
                service.SignOnDate, service.SignOffDate, service.EndOfContractDate, '2025-08-01')
            FROM dbo.CrewMembers AS member
            LEFT JOIN dbo.CrewServiceHistory AS service ON service.CrewMemberId = member.CrewMemberId
            WHERE member.CrewMemberId IN ('CREW177', 'CREW178');
            """);

        Assert.Equal([null, null], statuses);
    }

    [Theory]
    [InlineData("1980-07-30", "2025-07-29", 44)]
    [InlineData("1980-07-30", "2025-07-30", 45)]
    [InlineData("1980-07-30", "2025-07-31", 45)]
    [InlineData("1980-12-31", "2025-01-01", 44)]
    [InlineData("2000-02-29", "2025-02-27", 24)]
    [InlineData("2000-02-29", "2025-02-28", 25)]
    [InlineData("2000-02-29", "2024-02-28", 23)]
    [InlineData("2000-02-29", "2024-02-29", 24)]
    public async Task Age_counts_completed_years(string birthDate, string asOf, int expected)
    {
        var age = await database.ScalarAsync<int>(
            "SELECT dbo.fn_AgeInYears(@birthDate, @asOf);", new { birthDate, asOf });

        Assert.Equal(expected, age);
    }
}
