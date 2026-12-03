using ShipManagement.IntegrationTests.Support;

namespace ShipManagement.IntegrationTests.Schema;

public class ConstraintTests(DatabaseFixture database)
{
    private const int NullNotAllowed = 515;
    private const int ConstraintViolation = 547;
    private const int DuplicateKey = 2627;
    private const int InvalidInput = 50400;
    private const int NotFound = 50404;
    private const int Conflict = 50409;

    public static TheoryData<string, int> RejectedStatements => new()
    {
        // Amounts
        { "INSERT INTO dbo.Budgets (ShipCode, AccountNumber, AccountPeriod, BudgetValue) VALUES ('SHIP01', '7120000', '2025-01-01', -0.01)", ConstraintViolation },
        { "INSERT INTO dbo.AccountTransactions (ShipCode, AccountNumber, AccountPeriod, ActualValue) VALUES ('SHIP01', '7120000', '2025-01-01', -0.01)", ConstraintViolation },
        { "INSERT INTO dbo.Budgets (ShipCode, AccountNumber, AccountPeriod, BudgetValue) VALUES ('SHIP01', '7120000', '2025-01-01', NULL)", NullNotAllowed },
        { "INSERT INTO dbo.AccountTransactions (ShipCode, AccountNumber, AccountPeriod, ActualValue) VALUES ('SHIP01', '7120000', '2025-01-01', NULL)", NullNotAllowed },

        // Posting to a parent account is rejected by the api procedures, not the tables
        { "EXEC api.Budget_Create 'SHIP01', '7100000', '2025-01-01', 1", InvalidInput },
        { "EXEC api.AccountTransaction_Create 'SHIP01', '7000000', '2025-01-01', 1", InvalidInput },
        { "EXEC api.Budget_Create 'SHIP01', '1234567', '2025-01-01', 1", NotFound },
        { "EXEC api.AccountTransaction_Create 'NOPE', '7120000', '2025-01-01', 1", NotFound },
        { "EXEC api.Budget_Create 'SHIP01', '7120000', '2025-01-15', 1", InvalidInput },
        { "EXEC api.AccountTransaction_Create 'SHIP01', '7120000', '2025-01-01', -1", InvalidInput },

        // An unknown account, an unknown ship, or a date inside the month
        { "INSERT INTO dbo.Budgets (ShipCode, AccountNumber, AccountPeriod, BudgetValue) VALUES ('SHIP01', '1234567', '2025-01-01', 1)", ConstraintViolation },
        { "INSERT INTO dbo.Budgets (ShipCode, AccountNumber, AccountPeriod, BudgetValue) VALUES ('NOPE', '7120000', '2025-01-01', 1)", ConstraintViolation },
        { "INSERT INTO dbo.Budgets (ShipCode, AccountNumber, AccountPeriod, BudgetValue) VALUES ('SHIP01', '7120000', '2025-01-15', 1)", ConstraintViolation },
        { "INSERT INTO dbo.AccountTransactions (ShipCode, AccountNumber, AccountPeriod, ActualValue) VALUES ('SHIP01', '7120000', '2025-01-15', 1)", ConstraintViolation },

        // Chart of accounts
        { "INSERT INTO dbo.ChartOfAccounts (AccountNumber, AccountDescription, AccountType, ParentAccountNumber) VALUES ('8000001', N'x', 'Child', NULL)", ConstraintViolation },
        { "INSERT INTO dbo.ChartOfAccounts (AccountNumber, AccountDescription, AccountType, ParentAccountNumber) VALUES ('8000003', N'x', 'Parent', '8000003')", ConstraintViolation },
        { "INSERT INTO dbo.ChartOfAccounts (AccountNumber, AccountDescription, AccountType, ParentAccountNumber) VALUES ('8000004', N'x', 'Other', '7000000')", ConstraintViolation },
        { "INSERT INTO dbo.ChartOfAccounts (AccountNumber, AccountDescription, AccountType, ParentAccountNumber) VALUES ('80A0005', N'x', 'Child', '7100000')", ConstraintViolation },
        { "INSERT INTO dbo.ChartOfAccounts (AccountNumber, AccountDescription, AccountType, ParentAccountNumber) VALUES ('8000006', N'x', 'Child', '9999999')", ConstraintViolation },

        // Placing an account under a child is rejected by the api procedure, not the table
        { "EXEC api.ChartOfAccount_Create '8000002', N'x', 'Child', '7120000'", InvalidInput },
        { "EXEC api.ChartOfAccount_Create '8000007', N'x', 'Child', '9999999'", NotFound },
        { "EXEC api.ChartOfAccount_Create '8000008', N'x', 'ParentX', '7000000'", InvalidInput },
        { "EXEC api.ChartOfAccount_Create '8000009', N'x', 'Child', NULL", InvalidInput },
        { "EXEC api.ChartOfAccount_Create '80A0010', N'x', 'Child', '7100000'", InvalidInput },
        { "EXEC api.ChartOfAccount_Create '8000011', N'  ', 'Child', '7100000'", InvalidInput },
        { "EXEC api.ChartOfAccount_Create '7120000', N'x', 'Child', '7100000'", Conflict },

        // Ships
        { "INSERT INTO dbo.Ships (ShipCode, ShipName, FiscalYearCode) VALUES ('SHIP01', N'x', '0112')", DuplicateKey },
        { "INSERT INTO dbo.Ships (ShipCode, ShipName, FiscalYearCode) VALUES ('BADFY1', N'x', '0411')", ConstraintViolation },
        { "INSERT INTO dbo.Ships (ShipCode, ShipName, FiscalYearCode) VALUES ('BADFY2', N'x', 'ABCD')", ConstraintViolation },
        { "INSERT INTO dbo.Ships (ShipCode, ShipName, FiscalYearCode) VALUES ('BAD-1', N'x', '0112')", ConstraintViolation },
        { "INSERT INTO dbo.Ships (ShipCode, ShipName, FiscalYearCode) VALUES ('BADNAME', N'  ', '0112')", ConstraintViolation },
        { "INSERT INTO dbo.Ships (ShipCode, ShipName, FiscalYearCode, Status) VALUES ('BADSTAT', N'x', '0112', 'Sunk')", ConstraintViolation },

        // Crew
        { "INSERT INTO dbo.CrewMembers (CrewMemberId, FirstName, LastName, BirthDate, NationalityId, CurrentRankId) VALUES ('BADRANK1', N'x', N'x', '1990-01-01', 1, NULL)", NullNotAllowed },
        { "INSERT INTO dbo.CrewMembers (CrewMemberId, FirstName, LastName, BirthDate, NationalityId, CurrentRankId) VALUES ('BADRANK2', N'x', N'x', '1990-01-01', 1, 999)", ConstraintViolation },
        { "INSERT INTO dbo.CrewServiceHistory (CrewMemberId, RankId, ShipCode, SignOnDate, SignOffDate, EndOfContractDate) VALUES ('CREW001', 1, 'SHIP02', '2025-05-02', '2025-05-01', '2025-09-01')", ConstraintViolation },
        { "INSERT INTO dbo.CrewServiceHistory (CrewMemberId, RankId, ShipCode, SignOnDate, SignOffDate, EndOfContractDate) VALUES ('CREW001', 1, 'SHIP02', '2025-05-02', NULL, '2025-05-01')", ConstraintViolation },
        { "INSERT INTO dbo.CrewServiceHistory (CrewMemberId, RankId, ShipCode, SignOnDate, SignOffDate, EndOfContractDate) VALUES ('CREW001', 1, 'SHIP01', '2025-04-05', NULL, '2025-09-01')", DuplicateKey },
        { "INSERT INTO dbo.CrewServiceHistory (CrewMemberId, RankId, ShipCode, SignOnDate, SignOffDate, EndOfContractDate) VALUES ('NOBODY', 1, 'SHIP01', '2025-05-02', NULL, '2025-09-01')", ConstraintViolation },
        { "INSERT INTO dbo.CrewServiceHistory (CrewMemberId, RankId, ShipCode, SignOnDate, SignOffDate, EndOfContractDate) VALUES ('CREW001', 999, 'SHIP01', '2025-05-02', NULL, '2025-09-01')", ConstraintViolation },

        // Roles and users
        { "INSERT INTO dbo.Roles (RoleId, RoleName) VALUES (0, N'Zero')", ConstraintViolation },
        { "INSERT INTO dbo.Roles (RoleId, RoleName) VALUES (1, N'Duplicate id')", DuplicateKey },
        { "INSERT INTO dbo.Roles (RoleName) VALUES (N'No id')", NullNotAllowed },
        { "INSERT INTO dbo.Users (FullName, RoleId) VALUES (N'  ', 1)", ConstraintViolation },
        { "INSERT INTO dbo.Users (FullName, RoleId) VALUES (N'x', 255)", ConstraintViolation },
        { "EXEC api.User_Create N'x', 255", InvalidInput },
        { "EXEC api.User_Create N'x', 300", InvalidInput },
        { "EXEC api.User_Create N'x', NULL", InvalidInput },
        { "EXEC api.User_Create N'Jane2', 1", InvalidInput },
        { "EXEC api.User_Create N'O''Brien', 1", InvalidInput },
        { "EXEC api.User_Create N'Jane_Doe', 1", InvalidInput },
        { "EXEC api.User_Create N'Jane×Doe', 1", InvalidInput },
        { "EXEC api.User_Create N'Jane÷Doe', 1", InvalidInput },
        { "EXEC api.User_Create N'Ελένη', 1", InvalidInput },
        { "EXEC api.User_Create N'   ', 1", InvalidInput },
        { "EXEC api.User_Create N'', 1", InvalidInput },
        { "INSERT INTO dbo.UserShips (UserId, ShipCode) VALUES (1, 'NOPE')", ConstraintViolation },
    };

    [Theory]
    [MemberData(nameof(RejectedStatements))]
    public async Task Invalid_data_is_rejected_by_the_database(string statement, int expectedError) =>
        Assert.Equal(expectedError, await database.ErrorNumberAsync(statement));

    [Theory]
    [InlineData("José Ñúñez")]
    [InlineData("Zoë Müller")]
    [InlineData("Øystein Ærø")]
    [InlineData("Łukasz Żółć")]
    [InlineData("Ștefan Strauß")]
    [InlineData("ÀÖØöøɏ")]
    public async Task Accented_names_are_accepted_and_stored_unchanged(string name)
    {
        var created = await database.QueryAsync<(int UserId, string FullName)>(
            "EXEC api.User_Create @name, 1;", new { name });

        Assert.Equal(name, Assert.Single(created).FullName);
    }

    [Fact]
    public async Task Several_rows_for_one_period_are_allowed()
    {
        var ship = await database.AddShipAsync();

        await database.AddBudgetAsync(ship, "7135000", "2025-01", 0);
        await database.AddBudgetAsync(ship, "7135000", "2025-01", 1000);

        Assert.Equal(
            2, await database.ScalarAsync<int>("SELECT COUNT(*) FROM dbo.Budgets WHERE ShipCode = @ship;", new { ship }));
    }
}
