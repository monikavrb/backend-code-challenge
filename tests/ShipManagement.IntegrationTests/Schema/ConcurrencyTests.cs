using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;
using ShipManagement.IntegrationTests.Support;

namespace ShipManagement.IntegrationTests.Schema;

/// <summary>
/// Forces two calls to overlap: the first stays in an open transaction until the second is
/// seen waiting for it. Runs with read committed snapshot on (the Azure SQL default), where a
/// plain existence check does not see the first call's uncommitted row.
/// </summary>
public class ConcurrencyTests(ConcurrencyTests.SnapshotDatabase database)
    : IClassFixture<ConcurrencyTests.SnapshotDatabase>
{
    private const int Conflict = 50409;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Overlapping_assignments_create_one_row_and_both_succeed()
    {
        var user = await database.AddUserAsync();
        var ship = await database.AddShipAsync();

        var (first, second) = await OverlapAsync(connection => AssignAsync(connection.Connection, connection.Transaction, user, ship));

        Assert.True(await first);
        Assert.False(await second);
        Assert.Equal(1, await database.ScalarAsync<int>(
            "SELECT COUNT(*) FROM dbo.UserShips WHERE UserId = @user AND ShipCode = @ship;", new { user, ship }));
    }

    [Fact]
    public async Task Overlapping_budget_sets_create_one_row_and_both_succeed()
    {
        var ship = await database.AddShipAsync();
        var values = new Queue<decimal>([200m, 300m]);

        var (first, second) = await OverlapAsync(connection =>
            SetBudgetAsync(connection.Connection, connection.Transaction, ship, values.Dequeue()));

        Assert.True(await first);
        Assert.False(await second);
        Assert.Equal(
            [300m],
            await database.QueryAsync<decimal>(
                "SELECT BudgetValue FROM dbo.Budgets WHERE ShipCode = @ship;", new { ship }));
    }

    [Fact]
    public async Task Overlapping_ship_creation_reports_a_conflict()
    {
        var ship = DatabaseFixture.UniqueCode("R");

        var (first, second) = await OverlapAsync(async connection =>
        {
            await connection.Connection.ExecuteAsync(
                "api.Ship_Create",
                new { ShipCode = ship, ShipName = "Race", FiscalYearCode = "0112" },
                connection.Transaction,
                commandType: CommandType.StoredProcedure);
            return true;
        });

        Assert.True(await first);
        var exception = await Assert.ThrowsAsync<SqlException>(() => second);
        Assert.Equal(Conflict, exception.Number);
    }

    private static async Task<bool> AssignAsync(
        SqlConnection connection, SqlTransaction? transaction, int user, string ship)
    {
        var parameters = new DynamicParameters(new { UserId = user, ShipCode = ship });
        parameters.Add("Created", dbType: DbType.Boolean, direction: ParameterDirection.Output);

        await connection.ExecuteAsync(
            "api.UserShip_Assign", parameters, transaction, commandType: CommandType.StoredProcedure);

        return parameters.Get<bool>("Created");
    }

    private static async Task<bool> SetBudgetAsync(
        SqlConnection connection, SqlTransaction? transaction, string ship, decimal value)
    {
        var parameters = new DynamicParameters(new
        {
            ShipCode = ship,
            AccountNumber = "7120000",
            AccountPeriod = new DateTime(2025, 7, 1),
            BudgetValue = value,
        });
        parameters.Add("Created", dbType: DbType.Boolean, direction: ParameterDirection.Output);

        await connection.ExecuteAsync(
            "api.Budget_Set", parameters, transaction, commandType: CommandType.StoredProcedure);

        return parameters.Get<bool>("Created");
    }

    private async Task<(Task<T> First, Task<T> Second)> OverlapAsync<T>(
        Func<(SqlConnection Connection, SqlTransaction? Transaction), Task<T>> call)
    {
        await using var firstConnection = await database.OpenAsync();
        await using var secondConnection = await database.OpenAsync();
        await using var transaction = (SqlTransaction)await firstConnection.BeginTransactionAsync(Token);

        var first = call((firstConnection, transaction));
        await first;

        var second = call((secondConnection, null));
        await WaitUntilBlockedAsync(secondConnection.ServerProcessId, firstConnection.ServerProcessId);
        await transaction.CommitAsync(Token);

        // Let the second call finish before its connection is closed; callers inspect the outcome.
        await Task.WhenAny(second);
        return (first, second);
    }

    private async Task WaitUntilBlockedAsync(int blockedSession, int blockingSession)
    {
        for (var attempt = 0; attempt < 100; attempt++)
        {
            var blocked = await database.ScalarAsync<int>(
                "SELECT COUNT(*) FROM sys.dm_exec_requests WHERE session_id = @blockedSession AND blocking_session_id = @blockingSession;",
                new { blockedSession, blockingSession });

            if (blocked > 0)
            {
                return;
            }

            await Task.Delay(50, Token);
        }

        Assert.Fail("The second call did not wait for the first, so the calls did not overlap.");
    }

    public sealed class SnapshotDatabase : DatabaseFixture
    {
        public override async ValueTask InitializeAsync()
        {
            await base.InitializeAsync();
            await ExecuteAsync(
                "ALTER DATABASE CURRENT SET READ_COMMITTED_SNAPSHOT ON WITH ROLLBACK IMMEDIATE;");
        }
    }
}
