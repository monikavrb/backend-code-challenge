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
    // The script folders under database/, embedded by their relative path.
    private const string SchemaFolder = "01_schema";
    private const string FunctionsFolder = "02_functions";
    private const string ProceduresFolder = "03_procedures";
    private const string SecurityFolder = "04_security";
    private const string ReferenceDataFolder = "05_reference_data";
    private const string SampleDataFolder = "06_sample_data";

    // The embedded names use forward slashes on every platform; see the project file.
    private const char PathSeparator = '/';

    private static readonly Assembly ScriptAssembly = typeof(DatabaseMigrator).Assembly;

    /// <summary>Creates the database if needed, then brings it up to date.</summary>
    public static void Migrate(string connectionString, bool includeSampleData, IUpgradeLog log)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        ArgumentNullException.ThrowIfNull(log);

        EnsureDatabase.For.SqlDatabase(connectionString, log);

        var builder = DeployChanges.To
            .SqlDatabase(connectionString)
            .WithScriptsEmbeddedInAssembly(ScriptAssembly, InFolder(SchemaFolder), RunOnce(1))
            .WithScriptsEmbeddedInAssembly(ScriptAssembly, InFolder(FunctionsFolder), RunAlways(2))
            .WithScriptsEmbeddedInAssembly(ScriptAssembly, InFolder(ProceduresFolder), RunAlways(3))
            .WithScriptsEmbeddedInAssembly(ScriptAssembly, InFolder(SecurityFolder), RunAlways(4))
            .WithScriptsEmbeddedInAssembly(ScriptAssembly, InFolder(ReferenceDataFolder), RunAlways(5));

        if (includeSampleData)
        {
            builder = builder.WithScriptsEmbeddedInAssembly(ScriptAssembly, InFolder(SampleDataFolder), RunOnce(6));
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
        name => name.StartsWith(folder + PathSeparator, StringComparison.Ordinal);

    private static SqlScriptOptions RunOnce(int group) =>
        new() { ScriptType = ScriptType.RunOnce, RunGroupOrder = group };

    private static SqlScriptOptions RunAlways(int group) =>
        new() { ScriptType = ScriptType.RunAlways, RunGroupOrder = group };
}
