using ShipManagement.IntegrationTests.Support;

namespace ShipManagement.IntegrationTests.Schema;

/// <summary>Checks the sample data against each minimum stated in the brief.</summary>
public class SampleDataTests(DatabaseFixture database)
{
    [Fact]
    public async Task There_are_at_least_five_ships_with_both_statuses_and_calendars()
    {
        var ships = await database.QueryAsync<(string FiscalYearCode, string Status)>(
            "SELECT FiscalYearCode, Status FROM dbo.Ships WHERE ShipCode LIKE 'SHIP0_';");

        Assert.True(ships.Count >= 5);
        Assert.Contains(ships, ship => ship.Status == "Active");
        Assert.Contains(ships, ship => ship.Status == "Inactive");
        Assert.Contains(ships, ship => ship.FiscalYearCode == "0112");
        Assert.Contains(ships, ship => ship.FiscalYearCode == "0403");
    }

    [Fact]
    public async Task Every_ship_has_twenty_crew_members_and_five_ranks()
    {
        var ships = await database.QueryAsync<(string ShipCode, int Members, int Ranks)>(
            """
            SELECT ship.ShipCode, COUNT(DISTINCT service.CrewMemberId), COUNT(DISTINCT service.RankId)
            FROM dbo.Ships AS ship
            LEFT JOIN dbo.CrewServiceHistory AS service ON service.ShipCode = ship.ShipCode
            WHERE ship.ShipCode LIKE 'SHIP0_'
            GROUP BY ship.ShipCode;
            """);

        Assert.All(ships, ship => Assert.True(ship.Members >= 20, $"{ship.ShipCode} has {ship.Members} crew."));
        Assert.All(ships, ship => Assert.True(ship.Ranks >= 5, $"{ship.ShipCode} has {ship.Ranks} ranks."));
    }

    [Fact]
    public async Task Every_active_ship_has_every_status()
    {
        var statuses = await database.QueryAsync<(string ShipCode, int Statuses)>(
            """
            SELECT service.ShipCode, COUNT(DISTINCT dbo.fn_CrewServiceStatus(
                service.SignOnDate, service.SignOffDate, service.EndOfContractDate, CONVERT(DATE, SYSUTCDATETIME())))
            FROM dbo.CrewServiceHistory AS service
            INNER JOIN dbo.Ships AS ship ON ship.ShipCode = service.ShipCode AND ship.Status = 'Active'
            WHERE ship.ShipCode LIKE 'SHIP0_'
            GROUP BY service.ShipCode;
            """);

        Assert.Equal(4, statuses.Count);
        Assert.All(statuses, ship => Assert.Equal(4, ship.Statuses));
    }

    [Fact]
    public async Task Ranks_include_promotions_planned_promotions_and_people_without_a_contract()
    {
        const string differentRank =
            """
            SELECT COUNT(*) FROM dbo.CrewServiceHistory AS service
            INNER JOIN dbo.CrewMembers AS member ON member.CrewMemberId = service.CrewMemberId
            INNER JOIN dbo.Ranks AS served ON served.RankId = service.RankId
            INNER JOIN dbo.Ranks AS held ON held.RankId = member.CurrentRankId
            WHERE member.CrewMemberId LIKE 'CREW%'
            """;

        // A lower SeniorityOrder is a higher rank.
        Assert.True(await database.ScalarAsync<int>(
            differentRank + " AND service.SignOffDate IS NOT NULL AND held.SeniorityOrder < served.SeniorityOrder;") > 0);
        Assert.True(await database.ScalarAsync<int>(
            differentRank + " AND service.SignOnDate > SYSUTCDATETIME() AND held.SeniorityOrder > served.SeniorityOrder;") > 0);
        Assert.Equal(["CREW177", "CREW178"], await database.QueryAsync<string>(
            """
            SELECT CrewMemberId FROM dbo.CrewMembers AS member
            WHERE CrewMemberId LIKE 'CREW%'
              AND NOT EXISTS (SELECT 1 FROM dbo.CrewServiceHistory AS service WHERE service.CrewMemberId = member.CrewMemberId)
            ORDER BY CrewMemberId;
            """));
    }

    [Fact]
    public async Task Service_periods_overlap_on_a_ship_but_never_for_one_person()
    {
        const string overlap =
            "a.SignOnDate <= COALESCE(b.SignOffDate, b.EndOfContractDate) AND b.SignOnDate <= COALESCE(a.SignOffDate, a.EndOfContractDate)";

        var handovers = await database.ScalarAsync<int>(
            $"""
             SELECT COUNT(*) FROM dbo.CrewServiceHistory a
             INNER JOIN dbo.CrewServiceHistory b ON b.ShipCode = a.ShipCode AND b.RankId = a.RankId AND b.CrewMemberId <> a.CrewMemberId
             WHERE a.ShipCode LIKE 'SHIP0_' AND a.SignOffDate IS NOT NULL AND b.SignOffDate IS NULL AND {overlap};
             """);
        var doubleBooked = await database.ScalarAsync<int>(
            $"""
             SELECT COUNT(*) FROM dbo.CrewServiceHistory a
             INNER JOIN dbo.CrewServiceHistory b ON b.CrewMemberId = a.CrewMemberId AND b.ServiceHistoryId > a.ServiceHistoryId
             WHERE a.ShipCode LIKE 'SHIP0_' AND {overlap};
             """);

        Assert.True(handovers > 0);
        Assert.Equal(0, doubleBooked);
    }

    [Fact]
    public async Task Chart_of_accounts_has_five_parents_with_five_children()
    {
        var parents = await database.QueryAsync<int>(
            """
            SELECT COUNT(*) FROM dbo.ChartOfAccounts
            WHERE AccountType = 'Child' AND AccountNumber LIKE '7%'
            GROUP BY ParentAccountNumber;
            """);

        Assert.True(parents.Count >= 5);
        Assert.All(parents, children => Assert.True(children >= 5));
        Assert.True(await database.ScalarAsync<int>("SELECT MAX(AccountLevel) FROM dbo.fn_AccountHierarchy();") >= 2);
    }

    [Theory]
    [InlineData("dbo.Budgets", "BudgetValue", 12)]
    [InlineData("dbo.AccountTransactions", "ActualValue", 6)]
    public async Task Financial_data_covers_enough_ships_accounts_and_periods(
        string table, string column, int minimumPeriodsIn2025)
    {
        var ships = await database.QueryAsync<(string ShipCode, string FiscalYearCode, int Periods2024, int Periods2025, int Accounts)>(
            $"""
             SELECT ship.ShipCode, ship.FiscalYearCode,
                 COUNT(DISTINCT CASE WHEN YEAR(AccountPeriod) = 2024 THEN AccountPeriod END),
                 COUNT(DISTINCT CASE WHEN YEAR(AccountPeriod) = 2025 THEN AccountPeriod END),
                 COUNT(DISTINCT CASE WHEN {column} > 0 THEN AccountNumber END)
             FROM {table} AS fact
             INNER JOIN dbo.Ships AS ship ON ship.ShipCode = fact.ShipCode
             WHERE ship.ShipCode LIKE 'SHIP0_'
             GROUP BY ship.ShipCode, ship.FiscalYearCode;
             """);

        Assert.True(ships.Count >= 3);
        Assert.Contains(ships, ship => ship.FiscalYearCode == "0112");
        Assert.Contains(ships, ship => ship.FiscalYearCode == "0403");
        Assert.All(ships, ship => Assert.Equal(12, ship.Periods2024));
        Assert.All(ships, ship => Assert.True(ship.Periods2025 >= minimumPeriodsIn2025));
        Assert.All(ships, ship => Assert.True(ship.Accounts >= 5));
    }

    [Fact]
    public async Task Rows_given_in_the_brief_are_present()
    {
        Assert.Equal(2, await database.ScalarAsync<int>(
            """
            SELECT COUNT(*) FROM dbo.CrewServiceHistory
            WHERE ShipCode = 'SHIP01' AND SignOffDate IS NULL
              AND ((CrewMemberId = 'CREW001' AND SignOnDate = '2025-04-05' AND EndOfContractDate = '2025-07-05')
                OR (CrewMemberId = 'CREW002' AND SignOnDate = '2025-04-04' AND EndOfContractDate = '2025-07-04'));
            """));
        // The brief's two January budgets: 1000 is current and 0 is the replaced value.
        Assert.Equal([1000m], await database.QueryAsync<decimal>(
            "SELECT BudgetValue FROM dbo.Budgets WHERE ShipCode = 'SHIP01' AND AccountNumber = '7135000' AND AccountPeriod = '2025-01-01';"));
        Assert.Equal([0m], await database.QueryAsync<decimal>(
            "SELECT BudgetValue FROM dbo.BudgetsHistory WHERE ShipCode = 'SHIP01' AND AccountNumber = '7135000' AND AccountPeriod = '2025-01-01';"));
        Assert.Equal([0m, 300m, 700m], await database.QueryAsync<decimal>(
            "SELECT ActualValue FROM dbo.AccountTransactions WHERE ShipCode = 'SHIP01' AND AccountNumber = '7135000' AND AccountPeriod = '2025-01-01' ORDER BY ActualValue;"));
    }

    [Fact]
    public async Task Sample_transaction_corrections_are_in_the_history()
    {
        // A mis-keyed amount that was corrected: the old value is in the history, the new one is current.
        var corrected = await database.QueryAsync<(long TransactionId, decimal ActualValue)>(
            "SELECT TransactionId, ActualValue FROM dbo.AccountTransactionsHistory WHERE ShipCode = 'SHIP02' AND AccountNumber = '7320000';");
        var (correctedId, oldValue) = Assert.Single(corrected);
        Assert.Equal(12500m, oldValue);
        Assert.Equal(1250m, await database.ScalarAsync<decimal>(
            "SELECT ActualValue FROM dbo.AccountTransactions WHERE TransactionId = @correctedId;", new { correctedId }));

        // A duplicate that was deleted: only in the history.
        var deletedId = Assert.Single(await database.QueryAsync<long>(
            "SELECT TransactionId FROM dbo.AccountTransactionsHistory WHERE ShipCode = 'SHIP03' AND AccountNumber = '7420000';"));
        Assert.Equal(0, await database.ScalarAsync<int>(
            "SELECT COUNT(*) FROM dbo.AccountTransactions WHERE TransactionId = @deletedId;", new { deletedId }));

        // Both carry an invoice reference, which is how they would be found.
        Assert.Equal("INV-2025-0318", await database.ScalarAsync<string>(
            "SELECT Reference FROM dbo.AccountTransactions WHERE TransactionId = @correctedId;", new { correctedId }));
        Assert.Equal(1, await database.ScalarAsync<int>(
            "SELECT COUNT(*) FROM dbo.AccountTransactions WHERE ShipCode = 'SHIP03' AND Reference = N'INV-2025-0507';"));
    }
}
