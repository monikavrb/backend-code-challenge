using DbUp.Engine.Output;
using ShipManagement.DbMigrator;

const string DefaultConnectionString =
    @"Server=.\SQLEXPRESS;Database=ShipManagement;Integrated Security=true;TrustServerCertificate=true";

if (args.Any(argument => argument is "-h" or "--help"))
{
    Console.WriteLine("""
        Usage: dotnet run --project src/ShipManagement.DbMigrator -- [--seed] [--connection "<connection string>"]

          --seed         Also load the sample data.
          --connection   Target database. Falls back to the SHIP_DB_CONNECTION environment
                         variable, then to the local SQLEXPRESS instance.

        If APP_DB_LOGIN and APP_DB_PASSWORD are set, that SQL login is created and added
        to the execute-only application role.
        """);
    return 0;
}

try
{
    var connectionString = ReadOption(args, "--connection")
        ?? ReadEnvironment("SHIP_DB_CONNECTION")
        ?? DefaultConnectionString;

    DatabaseMigrator.Migrate(connectionString, includeSampleData: args.Contains("--seed"), new ConsoleUpgradeLog());

    if (ReadEnvironment("APP_DB_LOGIN") is { } login && ReadEnvironment("APP_DB_PASSWORD") is { } password)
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
