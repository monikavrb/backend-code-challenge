using System.Reflection;
using DbUp;
using DbUp.Engine;
using DbUp.Engine.Output;
using DbUp.Support;

namespace ShipManagement.DbMigrator;

/// <summary>
/// Deploys the SQL scripts in the database folder. Used by the command line tool,
/// Docker, CI and the integration tests, so every environment is built the same way.
/// </summary>
public static class DatabaseMigrator
{
    private static readonly Assembly ScriptAssembly = typeof(DatabaseMigrator).Assembly;

    /// <summary>Creates the database if needed, then brings it up to date.</summary>
    public static void Migrate(string connectionString, bool includeSampleData, IUpgradeLog log)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        ArgumentNullException.ThrowIfNull(log);

        EnsureDatabase.For.SqlDatabase(connectionString, log);

        var builder = DeployChanges.To
            .SqlDatabase(connectionString)
            .WithScriptsEmbeddedInAssembly(ScriptAssembly, InFolder("01_schema"), RunOnce(1))
            .WithScriptsEmbeddedInAssembly(ScriptAssembly, InFolder("02_functions"), RunAlways(2))
            .WithScriptsEmbeddedInAssembly(ScriptAssembly, InFolder("03_procedures"), RunAlways(3))
            .WithScriptsEmbeddedInAssembly(ScriptAssembly, InFolder("04_security"), RunAlways(4))
            .WithScriptsEmbeddedInAssembly(ScriptAssembly, InFolder("05_reference_data"), RunAlways(5));

        if (includeSampleData)
        {
            builder = builder.WithScriptsEmbeddedInAssembly(ScriptAssembly, InFolder("06_sample_data"), RunOnce(6));
        }

        var result = builder
            .WithVariablesDisabled()
            .WithTransactionPerScript()
            .LogTo(log)
            .Build()
            .PerformUpgrade();

        if (!result.Successful)
        {
            throw new InvalidOperationException(
                $"Database migration failed in script '{result.ErrorScript?.Name ?? "unknown"}'.",
                result.Error);
        }
    }

    private static Func<string, bool> InFolder(string folder) =>
        name => name.StartsWith(folder + "/", StringComparison.Ordinal);

    private static SqlScriptOptions RunOnce(int group) =>
        new() { ScriptType = ScriptType.RunOnce, RunGroupOrder = group };

    private static SqlScriptOptions RunAlways(int group) =>
        new() { ScriptType = ScriptType.RunAlways, RunGroupOrder = group };
}
