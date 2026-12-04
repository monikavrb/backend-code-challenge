using DbUp.Engine.Output;
using ShipManagement.DbMigrator;

const string DefaultConnectionString =
    @"Server=.\SQLEXPRESS;Database=ShipManagement;Integrated Security=true;TrustServerCertificate=true";

const string SeedOption = "--seed";
const string ConnectionOption = "--connection";
const string HelpOption = "--help";
const string ShortHelpOption = "-h";

const string ConnectionVariable = "SHIP_DB_CONNECTION";
const string LoginVariable = "APP_DB_LOGIN";
const string PasswordVariable = "APP_DB_PASSWORD";

if (args.Any(argument => argument is ShortHelpOption or HelpOption))
{
    Console.WriteLine($"""
        Usage: dotnet run --project src/ShipManagement.DbMigrator -- [{SeedOption}] [{ConnectionOption} "<connection string>"]

          {SeedOption}         Also load the sample data.
          {ConnectionOption}   Target database. Falls back to the {ConnectionVariable} environment
                         variable, then to the local SQLEXPRESS instance.

        If {LoginVariable} and {PasswordVariable} are set, that SQL login is created and added
        to the execute-only application role.
        """);
    return 0;
}

try
{
    var connectionString = ReadOption(args, ConnectionOption)
        ?? ReadEnvironment(ConnectionVariable)
        ?? DefaultConnectionString;

    DatabaseMigrator.Migrate(connectionString, includeSampleData: args.Contains(SeedOption), new ConsoleUpgradeLog());

    if (ReadEnvironment(LoginVariable) is { } login && ReadEnvironment(PasswordVariable) is { } password)
    {
        ApplicationLoginProvisioner.Provision(connectionString, login, password);
        Console.WriteLine("Application login is ready.");
    }

    Console.WriteLine("Database is up to date.");
    return 0;
}
catch (Exception exception)
{
    Console.Error.WriteLine(exception.Message);

    if (exception.InnerException is { } inner)
    {
        Console.Error.WriteLine(inner.Message);
    }

    return 1;
}

static string? ReadEnvironment(string name) =>
    Environment.GetEnvironmentVariable(name) is { Length: > 0 } value ? value : null;

static string? ReadOption(string[] arguments, string name)
{
    var index = Array.IndexOf(arguments, name);

    if (index < 0)
    {
        return null;
    }

    return index + 1 < arguments.Length
        ? arguments[index + 1]
        : throw new ArgumentException($"{name} needs a value.");
}
