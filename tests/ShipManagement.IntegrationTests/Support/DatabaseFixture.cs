using System.Data;
using Dapper;
using DbUp.Engine.Output;
using Microsoft.Data.SqlClient;
using ShipManagement.DbMigrator;
using ShipManagement.IntegrationTests.Support;

[assembly: AssemblyFixture(typeof(DatabaseFixture))]

namespace ShipManagement.IntegrationTests.Support;

/// <summary>
/// Deploys the real scripts to a new database on a real SQL Server and drops it afterwards.
/// Set TEST_SQL_CONNECTION to choose the server; the default is the local SQLEXPRESS instance.
/// An unreachable server fails the run rather than skipping it.
/// </summary>
public class DatabaseFixture : IAsyncLifetime
{
    private const string NamePrefix = "ShipManagement_Test_";

    private const string DefaultServer =
        @"Server=.\SQLEXPRESS;Integrated Security=true;TrustServerCertificate=true;Connect Timeout=10";

    private static int _sequence;

    private readonly string _databaseName = NamePrefix + Guid.NewGuid().ToString("N");

    static DatabaseFixture() => SqlMapper.AddTypeHandler(new DateOnlyHandler());

    public string ConnectionString => BuildConnectionString(_databaseName);

    public virtual ValueTask InitializeAsync()
    {
        Migrate();
        return ValueTask.CompletedTask;
    }

    public void Migrate() => DatabaseMigrator.Migrate(ConnectionString, includeSampleData: true, new NoOpUpgradeLog());

    public async ValueTask DisposeAsync()
    {
        SqlConnection.ClearAllPools();

        await using var connection = new SqlConnection(BuildConnectionString("master"));
        await connection.ExecuteAsync(
            $"""
             IF DB_ID(N'{_databaseName}') IS NOT NULL
             BEGIN
                 ALTER DATABASE [{_databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                 DROP DATABASE [{_databaseName}];
             END;
             """);

        GC.SuppressFinalize(this);
    }

    public async Task<SqlConnection> OpenAsync()
    {
        var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        return connection;
    }

    public async Task<int> ExecuteAsync(string sql, object? parameters = null)
    {
        await using var connection = await OpenAsync();
        return await connection.ExecuteAsync(sql, parameters);
    }

    public async Task<IReadOnlyList<T>> QueryAsync<T>(string sql, object? parameters = null)
    {
        await using var connection = await OpenAsync();
        return (await connection.QueryAsync<T>(sql, parameters)).AsList();
    }

    public async Task<T?> ScalarAsync<T>(string sql, object? parameters = null)
    {
        await using var connection = await OpenAsync();
        return await connection.ExecuteScalarAsync<T>(sql, parameters);
    }

    /// <summary>Runs a statement that must fail and returns the SQL Server error number.</summary>
    public async Task<int> ErrorNumberAsync(string sql, object? parameters = null)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => ExecuteAsync(sql, parameters));
        return exception.Number;
    }

    // Tests share one database, so each creates its own uniquely named rows.

    public static string UniqueCode(string prefix) => $"{prefix}{Interlocked.Increment(ref _sequence):D6}";

    public async Task<string> AddShipAsync(string fiscalYearCode = "0112", string status = "Active")
    {
        var shipCode = UniqueCode("T");
        await ExecuteAsync(
            "INSERT INTO dbo.Ships (ShipCode, ShipName, FiscalYearCode, Status) VALUES (@shipCode, N'Test ship', @fiscalYearCode, @status);",
            new { shipCode, fiscalYearCode, status });
        return shipCode;
    }

    public async Task<int> AddUserAsync() =>
        await ScalarAsync<int>(
            """
            INSERT INTO dbo.Users (FullName, RoleId) OUTPUT inserted.UserId
            SELECT N'Test user', RoleId FROM dbo.Roles WHERE RoleName = N'Accountant';
            """);

    public async Task<string> AddCrewAsync(
        string shipCode,
        string signOn,
        string endOfContract,
        string? signOff = null,
        string rank = "Oiler",
        string firstName = "First",
        string lastName = "Last",
        string birthDate = "1990-01-01",
        string nationality = "Greek",
        string? currentRank = null)
    {
        var crewMemberId = UniqueCode("C");
        await ExecuteAsync(
            """
            INSERT INTO dbo.CrewMembers (CrewMemberId, FirstName, LastName, BirthDate, NationalityId, CurrentRankId)
            SELECT @crewMemberId, @firstName, @lastName, @birthDate, nationality.NationalityId, ranks.RankId
            FROM dbo.Nationalities AS nationality
            CROSS JOIN dbo.Ranks AS ranks
            WHERE nationality.NationalityName = @nationality AND ranks.RankName = @currentRank;

            INSERT INTO dbo.CrewServiceHistory (CrewMemberId, RankId, ShipCode, SignOnDate, SignOffDate, EndOfContractDate)
            SELECT @crewMemberId, RankId, @shipCode, @signOn, @signOff, @endOfContract
            FROM dbo.Ranks WHERE RankName = @rank;
            """,
            new
            {
                crewMemberId, firstName, lastName, birthDate, nationality, shipCode, signOn, signOff, endOfContract, rank,
                currentRank = currentRank ?? rank,
            });
        return crewMemberId;
    }

    /// <summary>Creates or replaces the budget through api.Budget_Set.</summary>
    /// <returns>True when the budget is new.</returns>
    public async Task<bool> SetBudgetAsync(string shipCode, string account, string period, decimal value)
    {
        var parameters = new DynamicParameters(new
        {
            ShipCode = shipCode,
            AccountNumber = account,
            AccountPeriod = period + "-01",
            BudgetValue = value,
        });
        parameters.Add("Created", dbType: DbType.Boolean, direction: ParameterDirection.Output);

        await using var connection = await OpenAsync();
        await connection.ExecuteAsync("api.Budget_Set", parameters, commandType: CommandType.StoredProcedure);
        return parameters.Get<bool>("Created");
    }

    /// <returns>The new transaction's id.</returns>
    public Task<long> AddActualAsync(string shipCode, string account, string period, decimal value) =>
        ScalarAsync<long>(
            """
            INSERT INTO dbo.AccountTransactions (ShipCode, AccountNumber, AccountPeriod, ActualValue)
            OUTPUT inserted.TransactionId
            VALUES (@shipCode, @account, @period, @value);
            """,
            new { shipCode, account, period = period + "-01", value });

    private static string BuildConnectionString(string database)
    {
        var server = Environment.GetEnvironmentVariable("TEST_SQL_CONNECTION") is { Length: > 0 } configured
            ? configured
            : DefaultServer;

        return new SqlConnectionStringBuilder(server) { InitialCatalog = database }.ConnectionString;
    }

    private sealed class DateOnlyHandler : SqlMapper.TypeHandler<DateOnly>
    {
        public override DateOnly Parse(object value) => DateOnly.FromDateTime((DateTime)value);

        public override void SetValue(IDbDataParameter parameter, DateOnly value)
        {
            parameter.DbType = DbType.Date;
            parameter.Value = value.ToDateTime(TimeOnly.MinValue);
        }
    }
}
