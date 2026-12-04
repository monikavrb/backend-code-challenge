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
        // Amounts. Budgets use a month without one, so the key cannot clash first.
        { "INSERT INTO dbo.Budgets (ShipCode, AccountNumber, AccountPeriod, BudgetValue) VALUES ('SHIP01', '7120000', '2030-01-01', -0.01)", ConstraintViolation },
        { "INSERT INTO dbo.AccountTransactions (ShipCode, AccountNumber, AccountPeriod, ActualValue) VALUES ('SHIP01', '7120000', '2025-01-01', -0.01)", ConstraintViolation },
        { "INSERT INTO dbo.Budgets (ShipCode, AccountNumber, AccountPeriod, BudgetValue) VALUES ('SHIP01', '7120000', '2030-01-01', NULL)", NullNotAllowed },
        { "INSERT INTO dbo.AccountTransactions (ShipCode, AccountNumber, AccountPeriod, ActualValue) VALUES ('SHIP01', '7120000', '2025-01-01', NULL)", NullNotAllowed },

        // One budget per ship, account and month
        { "INSERT INTO dbo.Budgets (ShipCode, AccountNumber, AccountPeriod, BudgetValue) VALUES ('SHIP01', '7120000', '2025-01-01', 1)", DuplicateKey },

        // Posting to a parent account is rejected by the api procedures, not the tables
        { "DECLARE @created BIT; EXEC api.Budget_Set 'SHIP01', '7100000', '2025-01-01', 1, @created OUTPUT", InvalidInput },
        { "EXEC api.AccountTransaction_Create 'SHIP01', '7000000', '2025-01-01', 1", InvalidInput },
        { "DECLARE @created BIT; EXEC api.Budget_Set 'SHIP01', '1234567', '2025-01-01', 1, @created OUTPUT", NotFound },
        { "DECLARE @created BIT; EXEC api.Budget_Set 'NOPE', '7120000', '2025-01-01', 1, @created OUTPUT", NotFound },
        { "EXEC api.AccountTransaction_Create 'NOPE', '7120000', '2025-01-01', 1", NotFound },
        { "DECLARE @created BIT; EXEC api.Budget_Set 'SHIP01', '7120000', '2025-01-15', 1, @created OUTPUT", InvalidInput },
        { "DECLARE @created BIT; EXEC api.Budget_Set 'SHIP01', '7120000', NULL, 1, @created OUTPUT", InvalidInput },
        { "DECLARE @created BIT; EXEC api.Budget_Set 'SHIP01', '7120000', '2025-01-01', -0.01, @created OUTPUT", InvalidInput },
        { "DECLARE @created BIT; EXEC api.Budget_Set 'SHIP01', '7120000', '2025-01-01', NULL, @created OUTPUT", InvalidInput },

        // Reading, listing and deleting budgets
        { "EXEC api.Budget_Get 'SHIP01', '7120000', '2030-01-01'", NotFound },
        { "EXEC api.Budget_Get 'NOPE', '7120000', '2025-01-01'", NotFound },
        { "EXEC api.Budget_Get 'SHIP01', '7120000', '2025-01-15'", InvalidInput },
        { "EXEC api.Budget_Get 'SHIP01', '7120000', NULL", InvalidInput },
        { "EXEC api.Budget_Delete 'SHIP01', '7120000', '2030-01-01'", NotFound },
        { "EXEC api.Budget_Delete 'NOPE', '7120000', '2025-01-01'", NotFound },
        { "EXEC api.Budget_Delete 'SHIP01', '7120000', '2025-01-15'", InvalidInput },
        { "EXEC api.Budget_Delete 'SHIP01', NULL, '2025-01-01'", InvalidInput },
        { "DECLARE @total INT; EXEC api.Budget_List @ShipCode = 'NOPE', @TotalCount = @total OUTPUT", NotFound },
        { "DECLARE @total INT; EXEC api.Budget_List @ShipCode = 'SHIP01', @AccountPeriod = '2025-01-15', @TotalCount = @total OUTPUT", InvalidInput },
        { "DECLARE @total INT; EXEC api.Budget_List @ShipCode = 'SHIP01', @AccountNumber = '71A', @TotalCount = @total OUTPUT", InvalidInput },
        { "DECLARE @total INT; EXEC api.Budget_List @ShipCode = 'SHIP01', @PageNumber = 0, @TotalCount = @total OUTPUT", InvalidInput },
        { "EXEC api.AccountTransaction_Create 'SHIP01', '7120000', '2025-01-01', -1", InvalidInput },
        { "EXEC api.AccountTransaction_Create 'SHIP01', '7120000', '2025-01-01', NULL", InvalidInput },
        { "EXEC api.AccountTransaction_Create 'SHIP01', '7120000', '2025-01-15', 1", InvalidInput },
        { "EXEC api.AccountTransaction_Create 'SHIP01', '7120000', NULL, 1", InvalidInput },
        { "EXEC api.AccountTransaction_Create 'SHIP01', '1234567', '2025-01-01', 1", NotFound },

        // Transaction reference and description: too long, including when only a leading space
        // makes it too long, and blank text stored directly
        { "DECLARE @text NVARCHAR(300) = REPLICATE(N'a', 51); EXEC api.AccountTransaction_Create 'SHIP01', '7120000', '2025-01-01', 1, @text", InvalidInput },
        { "DECLARE @text NVARCHAR(300) = N' ' + REPLICATE(N'a', 50); EXEC api.AccountTransaction_Create 'SHIP01', '7120000', '2025-01-01', 1, @text", InvalidInput },
        { "DECLARE @text NVARCHAR(300) = REPLICATE(N'a', 201); EXEC api.AccountTransaction_Create 'SHIP01', '7120000', '2025-01-01', 1, NULL, @text", InvalidInput },
        { "DECLARE @text NVARCHAR(300) = REPLICATE(N'a', 201); EXEC api.AccountTransaction_Update 'SHIP01', 1, '7120000', '2025-01-01', 1, NULL, @text", InvalidInput },
        { "DECLARE @text NVARCHAR(300) = REPLICATE(N'a', 51); DECLARE @total INT; EXEC api.AccountTransaction_List @ShipCode = 'SHIP01', @Reference = @text, @TotalCount = @total OUTPUT", InvalidInput },
        { "INSERT INTO dbo.AccountTransactions (ShipCode, AccountNumber, AccountPeriod, ActualValue, Reference) VALUES ('SHIP01', '7120000', '2025-01-01', 1, N'  ')", ConstraintViolation },
        { "INSERT INTO dbo.AccountTransactions (ShipCode, AccountNumber, AccountPeriod, ActualValue, Description) VALUES ('SHIP01', '7120000', '2025-01-01', 1, N'')", ConstraintViolation },

        // Correcting, deleting, reading and listing transactions
        { "EXEC api.AccountTransaction_GetById 'SHIP01', -1", NotFound },
        { "EXEC api.AccountTransaction_GetById 'NOPE', 1", NotFound },
        { "EXEC api.AccountTransaction_Delete 'SHIP01', -1", NotFound },
        { "EXEC api.AccountTransaction_Delete 'NOPE', 1", NotFound },
        { "EXEC api.AccountTransaction_Update 'SHIP01', -1, '7120000', '2025-01-01', 1", NotFound },
        { "EXEC api.AccountTransaction_Update 'NOPE', 1, '7120000', '2025-01-01', 1", NotFound },
        { "EXEC api.AccountTransaction_Update 'SHIP01', 1, '7100000', '2025-01-01', 1", InvalidInput },
        { "EXEC api.AccountTransaction_Update 'SHIP01', 1, '1234567', '2025-01-01', 1", NotFound },
        { "EXEC api.AccountTransaction_Update 'SHIP01', 1, '7120000', '2025-01-15', 1", InvalidInput },
        { "EXEC api.AccountTransaction_Update 'SHIP01', 1, '7120000', NULL, 1", InvalidInput },
        { "EXEC api.AccountTransaction_Update 'SHIP01', 1, '7120000', '2025-01-01', -0.01", InvalidInput },
        { "EXEC api.AccountTransaction_Update 'SHIP01', 1, '7120000', '2025-01-01', NULL", InvalidInput },
        { "DECLARE @total INT; EXEC api.AccountTransaction_List @ShipCode = 'NOPE', @TotalCount = @total OUTPUT", NotFound },
        { "DECLARE @total INT; EXEC api.AccountTransaction_List @ShipCode = 'SHIP01', @AccountPeriod = '2025-01-15', @TotalCount = @total OUTPUT", InvalidInput },
        { "DECLARE @total INT; EXEC api.AccountTransaction_List @ShipCode = 'SHIP01', @AccountNumber = '71A', @TotalCount = @total OUTPUT", InvalidInput },
        { "DECLARE @total INT; EXEC api.AccountTransaction_List @ShipCode = 'SHIP01', @PageSize = 101, @TotalCount = @total OUTPUT", InvalidInput },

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

        // Values too long for the column are rejected, not silently cut short
        { "DECLARE @name NVARCHAR(200) = REPLICATE(N'a', 101); EXEC api.User_Create @name, 1", InvalidInput },
        { "DECLARE @created BIT; EXEC api.UserShip_Assign 1, 'ABCDEFGHIJX', @created OUTPUT", InvalidInput },
        { "DECLARE @created BIT; EXEC api.UserShip_Assign 1, 'SHIP01    x', @created OUTPUT", InvalidInput },
        { "EXEC api.UserShip_Unassign 1, 'ABCDEFGHIJX'", InvalidInput },
        { "EXEC api.UserShip_Unassign 1, 'SHIP01    x'", InvalidInput },

        // Ship codes must be 1 to 10 letters or digits
        { "DECLARE @created BIT; EXEC api.UserShip_Assign 1, 'SHIP01 ', @created OUTPUT", InvalidInput },
        { "DECLARE @created BIT; EXEC api.UserShip_Assign 1, '', @created OUTPUT", InvalidInput },
        { "DECLARE @created BIT; EXEC api.UserShip_Assign 1, NULL, @created OUTPUT", InvalidInput },
        { "EXEC api.UserShip_Unassign 1, 'SHIP-01'", InvalidInput },
        { "EXEC api.UserShip_Unassign 1, NULL", InvalidInput },
        { "EXEC api.Ship_Create ' SHIP77', N'x', '0112'", InvalidInput },

        // Every api procedure with a ship code: 'SHIP01    x' used to be cut to 'SHIP01    ',
        // which matches SHIP01 because = ignores trailing spaces
        { "EXEC api.Ship_GetByCode 'SHIP01    x'", InvalidInput },
        { "EXEC api.Ship_GetByCode 'ABCDEFGHIJX'", InvalidInput },
        { "EXEC api.Ship_Create 'SHIP01    x', N'x', '0112'", InvalidInput },
        { "EXEC api.Ship_Create '  SHIP0912345', N'x', '0112'", InvalidInput },
        { "DECLARE @total INT; EXEC api.Crew_ListByShip @ShipCode = 'SHIP01    x', @TotalCount = @total OUTPUT", InvalidInput },
        { "EXEC api.FinancialReport_GetDetail 'SHIP01    x', '2025-07-01'", InvalidInput },
        { "EXEC api.FinancialReport_GetSummary 'SHIP01    x', '2025-07-01'", InvalidInput },
        { "DECLARE @created BIT; EXEC api.Budget_Set 'SHIP01    x', '7120000', '2025-01-01', 1, @created OUTPUT", InvalidInput },
        { "EXEC api.Budget_Get 'SHIP01    x', '7120000', '2025-01-01'", InvalidInput },
        { "EXEC api.Budget_Delete 'SHIP01    x', '7120000', '2025-01-01'", InvalidInput },
        { "DECLARE @total INT; EXEC api.Budget_List @ShipCode = 'SHIP01    x', @TotalCount = @total OUTPUT", InvalidInput },
        { "EXEC api.AccountTransaction_Create 'SHIP01    x', '7120000', '2025-01-01', 1", InvalidInput },
        { "EXEC api.AccountTransaction_GetById 'SHIP01    x', 1", InvalidInput },
        { "EXEC api.AccountTransaction_Update 'SHIP01    x', 1, '7120000', '2025-01-01', 1", InvalidInput },
        { "EXEC api.AccountTransaction_Delete 'SHIP01    x', 1", InvalidInput },
        { "DECLARE @total INT; EXEC api.AccountTransaction_List @ShipCode = 'SHIP01    x', @TotalCount = @total OUTPUT", InvalidInput },

        // Account numbers: '7120000   x' used to be cut to '7120000   ', which matches 7120000
        { "DECLARE @created BIT; EXEC api.Budget_Set 'SHIP01', '7120000   x', '2025-01-01', 1, @created OUTPUT", InvalidInput },
        { "DECLARE @created BIT; EXEC api.Budget_Set 'SHIP01', '12345678901', '2025-01-01', 1, @created OUTPUT", InvalidInput },
        { "EXEC api.Budget_Get 'SHIP01', '7120000   x', '2025-01-01'", InvalidInput },
        { "EXEC api.Budget_Delete 'SHIP01', '7120000   x', '2025-01-01'", InvalidInput },
        { "DECLARE @total INT; EXEC api.Budget_List @ShipCode = 'SHIP01', @AccountNumber = '7120000   x', @TotalCount = @total OUTPUT", InvalidInput },
        { "EXEC api.AccountTransaction_Create 'SHIP01', '7120000   x', '2025-01-01', 1", InvalidInput },
        { "EXEC api.AccountTransaction_Create 'SHIP01', NULL, '2025-01-01', 1", InvalidInput },
        { "EXEC api.AccountTransaction_Update 'SHIP01', 1, '7120000   x', '2025-01-01', 1", InvalidInput },
        { "DECLARE @total INT; EXEC api.AccountTransaction_List @ShipCode = 'SHIP01', @AccountNumber = '7120000   x', @TotalCount = @total OUTPUT", InvalidInput },
        { "EXEC api.ChartOfAccount_Create '8000012   x', N'x', 'Child', '7100000'", InvalidInput },
        { "EXEC api.ChartOfAccount_Create '8000013', N'x', 'Child', '7100000   x'", InvalidInput },
        { "EXEC api.ChartOfAccount_Create ' 8000014', N'x', 'Child', '7100000'", InvalidInput },

        // Names and descriptions too long for the column, including ones that would fit once
        // trimmed because the parameter cut them short
        { "DECLARE @name NVARCHAR(200) = N' ' + REPLICATE(N'a', 150); EXEC api.User_Create @name, 1", InvalidInput },
        { "DECLARE @name NVARCHAR(200) = REPLICATE(N'a', 101); EXEC api.Ship_Create 'LONGNAME1', @name, '0112'", InvalidInput },
        { "DECLARE @name NVARCHAR(200) = N' ' + REPLICATE(N'a', 150); EXEC api.Ship_Create 'LONGNAME2', @name, '0112'", InvalidInput },
        { "DECLARE @text NVARCHAR(300) = REPLICATE(N'a', 151); EXEC api.ChartOfAccount_Create '8000015', @text, 'Child', '7100000'", InvalidInput },
        { "DECLARE @text NVARCHAR(300) = N' ' + REPLICATE(N'a', 200); EXEC api.ChartOfAccount_Create '8000016', @text, 'Child', '7100000'", InvalidInput },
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
    public async Task A_name_of_exactly_100_characters_is_accepted()
    {
        var name = new string('a', 100);

        var created = await database.QueryAsync<(int UserId, string FullName)>(
            "EXEC api.User_Create @name, 1;", new { name });

        Assert.Equal(name, Assert.Single(created).FullName);
    }

    [Fact]
    public async Task A_ship_name_of_exactly_100_characters_is_accepted()
    {
        var name = new string('a', 100);

        var created = await database.QueryAsync<(string ShipCode, string ShipName)>(
            "EXEC api.Ship_Create @code, @name, '0112';", new { code = DatabaseFixture.UniqueCode("N"), name });

        Assert.Equal(name, Assert.Single(created).ShipName);
    }

    [Fact]
    public async Task An_account_description_of_exactly_150_characters_is_accepted()
    {
        var description = new string('a', 150);

        var created = await database.QueryAsync<(string AccountNumber, string AccountDescription)>(
            "EXEC api.ChartOfAccount_Create '8000017', @description, 'Child', '7100000';", new { description });

        Assert.Equal(description, Assert.Single(created).AccountDescription);
    }

    // With a VARCHAR(10) parameter, 'T000001   x' was cut to 'T000001   ', which matches
    // T000001 because = ignores trailing spaces, so the wrong assignment was removed.
    [Fact]
    public async Task A_too_long_ship_code_does_not_unassign_a_similar_ship()
    {
        var user = await database.AddUserAsync();
        var ship = await database.AddShipAsync();
        await database.ExecuteAsync(
            "INSERT INTO dbo.UserShips (UserId, ShipCode) VALUES (@user, @ship);", new { user, ship });

        var error = await database.ErrorNumberAsync(
            "EXEC api.UserShip_Unassign @user, @code;", new { user, code = ship.PadRight(10) + "x" });

        Assert.Equal(InvalidInput, error);
        Assert.Equal(
            1, await database.ScalarAsync<int>("SELECT COUNT(*) FROM dbo.UserShips WHERE UserId = @user;", new { user }));
    }

    [Fact]
    public async Task Several_actual_rows_for_one_period_are_allowed()
    {
        var ship = await database.AddShipAsync();

        await database.AddActualAsync(ship, "7135000", "2025-01", 300);
        await database.AddActualAsync(ship, "7135000", "2025-01", 700);

        Assert.Equal(
            2, await database.ScalarAsync<int>("SELECT COUNT(*) FROM dbo.AccountTransactions WHERE ShipCode = @ship;", new { ship }));
    }

    [Fact]
    public async Task Setting_a_budget_again_replaces_it_and_keeps_the_old_value()
    {
        var ship = await database.AddShipAsync();

        // The second call uses a lower-case code; the stored code comes from dbo.Ships.
        Assert.True(await database.SetBudgetAsync(ship.ToLowerInvariant(), "7135000", "2025-01", 0));
        Assert.False(await database.SetBudgetAsync(ship, "7135000", "2025-01", 1000));

        Assert.Equal(
            [(ship, 1000m)],
            await database.QueryAsync<(string, decimal)>(
                "SELECT ShipCode, BudgetValue FROM dbo.Budgets WHERE ShipCode = @ship;", new { ship }));
        Assert.Equal(
            [0m],
            await database.QueryAsync<decimal>(
                "SELECT BudgetValue FROM dbo.BudgetsHistory WHERE ShipCode = @ship;", new { ship }));
    }

    [Fact]
    public async Task Setting_the_same_value_adds_no_history()
    {
        var ship = await database.AddShipAsync();

        await database.SetBudgetAsync(ship, "7135000", "2025-01", 500);
        Assert.False(await database.SetBudgetAsync(ship, "7135000", "2025-01", 500.00m));

        Assert.Equal(
            0, await database.ScalarAsync<int>("SELECT COUNT(*) FROM dbo.BudgetsHistory WHERE ShipCode = @ship;", new { ship }));
    }

    [Fact]
    public async Task Budget_set_returns_the_current_budget()
    {
        var ship = await database.AddShipAsync();

        var rows = await database.QueryAsync<(string ShipCode, string AccountNumber, DateTime AccountPeriod, decimal BudgetValue)>(
            "DECLARE @created BIT; EXEC api.Budget_Set @code, '7135000', '2025-01-01', 12.5, @created OUTPUT;",
            new { code = ship.ToLowerInvariant() });

        Assert.Equal((ship, "7135000", new DateTime(2025, 1, 1), 12.50m), Assert.Single(rows));
    }
}
