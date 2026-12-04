using ShipManagement.IntegrationTests.Support;

namespace ShipManagement.IntegrationTests.Schema;

/// <summary>Uses its own database because redeploying would disturb tests running in parallel.</summary>
public class MigrationTests(MigrationTests.OwnDatabase database) : IClassFixture<MigrationTests.OwnDatabase>
{
    private const string RowCounts =
        """
        SELECT tables.name + ':' + CONVERT(VARCHAR(20), SUM(partitions.rows))
        FROM sys.tables AS tables
        INNER JOIN sys.partitions AS partitions
            ON partitions.object_id = tables.object_id AND partitions.index_id IN (0, 1)
        WHERE tables.schema_id = SCHEMA_ID('dbo') AND tables.name <> 'SchemaVersions'
        GROUP BY tables.name
        ORDER BY tables.name;
        """;

    [Fact]
    public async Task Deploying_again_changes_no_data()
    {
        var before = await database.QueryAsync<string>(RowCounts);

        database.Migrate();

        Assert.Equal(12, before.Count);
        Assert.DoesNotContain(before, table => table.EndsWith(":0"));
        Assert.Equal(before, await database.QueryAsync<string>(RowCounts));
    }

    [Fact]
    public async Task Every_module_is_created_with_quoted_identifiers_on()
    {
        var invalid = await database.QueryAsync<string>(
            """
            SELECT OBJECT_NAME(object_id) FROM sys.sql_modules
            WHERE uses_quoted_identifier = 0 OR uses_ansi_nulls = 0;
            """);

        Assert.Empty(invalid);
    }

    public sealed class OwnDatabase : DatabaseFixture;
}
