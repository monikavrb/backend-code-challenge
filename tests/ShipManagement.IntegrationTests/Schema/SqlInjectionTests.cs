using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;
using ShipManagement.IntegrationTests.Support;

namespace ShipManagement.IntegrationTests.Schema;

/// <summary>
/// Calls api.User_Create the way the application does, as a stored procedure with parameters,
/// without the API's validation in front. The payloads try to drop a canary table that nothing
/// references, so DROP TABLE would succeed if the text were ever run as SQL. The tests connect as
/// an administrator, so the parameters are what stops it, not permissions.
/// </summary>
public class SqlInjectionTests(DatabaseFixture database) : IAsyncLifetime
{
    private const int InvalidInput = 50400;
    private const int ConversionFailed = 8114;

    public async ValueTask InitializeAsync() =>
        await database.ExecuteAsync("CREATE TABLE dbo.ProcedureInjectionCanary (Id INT NOT NULL);");

    public async ValueTask DisposeAsync()
    {
        await database.ExecuteAsync("DROP TABLE IF EXISTS dbo.ProcedureInjectionCanary;");
        GC.SuppressFinalize(this);
    }

    [Theory]
    [InlineData("Jane'); DROP TABLE dbo.ProcedureInjectionCanary; --")]
    [InlineData("Jane; DROP TABLE dbo.ProcedureInjectionCanary")]
    [InlineData("' OR 1=1; DROP TABLE dbo.ProcedureInjectionCanary; --")]
    [InlineData("'; EXEC('DROP TABLE dbo.ProcedureInjectionCanary'); --")]
    public async Task Sql_in_a_name_is_rejected_and_never_run(string name)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => CreateUserAsync(name, 1));

        Assert.Equal(InvalidInput, exception.Number);
        await AssertCanaryExistsAsync();
    }

    [Fact]
    public async Task Sql_made_only_of_letters_is_stored_as_a_name_and_never_run()
    {
        const string name = "DROP TABLE ProcedureInjectionCanary";

        var user = await CreateUserAsync(name, 1);

        Assert.Equal(name, user.FullName);
        await AssertCanaryExistsAsync();
    }

    [Theory]
    [InlineData("1; DROP TABLE dbo.ProcedureInjectionCanary")]
    [InlineData("1); DROP TABLE dbo.ProcedureInjectionCanary; --")]
    public async Task Sql_in_a_role_id_is_rejected_and_never_run(string roleId)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => CreateUserAsync("Jane", roleId));

        Assert.Equal(ConversionFailed, exception.Number);
        await AssertCanaryExistsAsync();
    }

    private async Task<(int UserId, string FullName)> CreateUserAsync(string fullName, object roleId)
    {
        await using var connection = await database.OpenAsync();
        return await connection.QuerySingleAsync<(int UserId, string FullName)>(new CommandDefinition(
            "api.User_Create",
            new { FullName = fullName, RoleId = roleId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: TestContext.Current.CancellationToken));
    }

    private async Task AssertCanaryExistsAsync() =>
        Assert.NotNull(await database.ScalarAsync<int?>("SELECT OBJECT_ID('dbo.ProcedureInjectionCanary');"));
}
