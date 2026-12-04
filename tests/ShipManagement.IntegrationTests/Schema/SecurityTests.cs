using Dapper;
using Microsoft.Data.SqlClient;
using ShipManagement.IntegrationTests.Support;

namespace ShipManagement.IntegrationTests.Schema;

/// <summary>Runs as a member of the application role to prove it can only use the api procedures.</summary>
public class SecurityTests(DatabaseFixture database) : IAsyncLifetime
{
    private const int PermissionDenied = 229;

    private readonly string _user = DatabaseFixture.UniqueCode("app");

    public async ValueTask InitializeAsync() => await database.ExecuteAsync(
        $"CREATE USER [{_user}] WITHOUT LOGIN; ALTER ROLE ship_api_executor ADD MEMBER [{_user}];");

    public async ValueTask DisposeAsync()
    {
        await database.ExecuteAsync($"DROP USER [{_user}];");
        GC.SuppressFinalize(this);
    }

    [Theory]
    [InlineData("DECLARE @n INT; EXEC api.User_List @TotalCount = @n OUTPUT;")]
    [InlineData("DECLARE @n INT; EXEC api.Ship_List @TotalCount = @n OUTPUT;")]
    [InlineData("DECLARE @n INT; EXEC api.Crew_ListByShip @ShipCode = 'SHIP01', @TotalCount = @n OUTPUT;")]
    [InlineData("EXEC api.FinancialReport_GetDetail 'SHIP01', '2025-07-01';")]
    [InlineData("EXEC api.FinancialReport_GetSummary 'SHIP01', '2025-07-01';")]
    [InlineData("EXEC api.User_Create N'Role test', 5;")]
    [InlineData("EXEC api.Role_List;")]
    [InlineData("DECLARE @created BIT; EXEC api.Budget_Set 'SHIP01', '7120000', '2025-01-01', 100, @created OUTPUT;")]
    [InlineData("EXEC api.Budget_Get 'SHIP01', '7120000', '2025-01-01';")]
    [InlineData("DECLARE @n INT; EXEC api.Budget_List @ShipCode = 'SHIP01', @TotalCount = @n OUTPUT;")]
    [InlineData("EXEC api.Budget_Delete 'SHIP01', '7120000', '2025-01-01';")]
    [InlineData("EXEC api.AccountTransaction_Create 'SHIP01', '7120000', '2025-01-01', 100;")]
    [InlineData("DECLARE @n INT; EXEC api.AccountTransaction_List @ShipCode = 'SHIP01', @TotalCount = @n OUTPUT;")]
    [InlineData(
        """
        DECLARE @created TABLE (TransactionId BIGINT, ShipCode VARCHAR(10), AccountNumber VARCHAR(10), AccountPeriod DATE, ActualValue DECIMAL(18, 2), Reference NVARCHAR(50), Description NVARCHAR(200));
        INSERT INTO @created EXEC api.AccountTransaction_Create 'SHIP01', '7120000', '2025-01-01', 100;
        DECLARE @id BIGINT = (SELECT TransactionId FROM @created);
        EXEC api.AccountTransaction_GetById 'SHIP01', @id;
        EXEC api.AccountTransaction_Update 'SHIP01', @id, '7135000', '2025-02-01', 90;
        EXEC api.AccountTransaction_Delete 'SHIP01', @id;
        """)]
    [InlineData("EXEC api.ChartOfAccount_Create '7170000', N'Security test', 'Child', '7100000';")]
    public async Task Api_procedures_can_be_executed(string sql) => await RunAsAppAsync(sql);

    [Theory]
    [InlineData("SELECT TOP (1) 1 FROM dbo.Users;")]
    [InlineData("SELECT TOP (1) 1 FROM dbo.Ships;")]
    [InlineData("SELECT TOP (1) 1 FROM dbo.CrewMembers;")]
    [InlineData("SELECT TOP (1) 1 FROM dbo.CrewServiceHistory;")]
    [InlineData("SELECT TOP (1) 1 FROM dbo.Budgets;")]
    [InlineData("SELECT TOP (1) 1 FROM dbo.BudgetsHistory;")]
    [InlineData("SELECT TOP (1) 1 FROM dbo.AccountTransactions;")]
    [InlineData("SELECT TOP (1) 1 FROM dbo.AccountTransactionsHistory;")]
    [InlineData("INSERT INTO dbo.Roles (RoleId, RoleName) VALUES (200, N'Intruder');")]
    [InlineData("UPDATE dbo.Ships SET Status = 'Inactive';")]
    [InlineData("DELETE FROM dbo.UserShips;")]
    [InlineData("EXEC dbo.usp_FinancialReport 'SHIP01', '2025-07-01', 0;")]
    public async Task Everything_else_is_denied(string sql)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => RunAsAppAsync(sql));

        Assert.Equal(PermissionDenied, exception.Number);
    }

    private async Task RunAsAppAsync(string sql)
    {
        await using var connection = await database.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync(TestContext.Current.CancellationToken);

        await connection.ExecuteAsync($"EXECUTE AS USER = '{_user}';", transaction: transaction);

        try
        {
            await connection.ExecuteAsync(sql, transaction: transaction);
        }
        finally
        {
            await connection.ExecuteAsync("REVERT;", transaction: transaction);
            await transaction.RollbackAsync(CancellationToken.None);
        }
    }
}
