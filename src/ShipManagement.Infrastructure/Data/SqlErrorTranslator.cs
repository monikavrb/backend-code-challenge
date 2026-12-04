using ShipManagement.Core.Exceptions;

namespace ShipManagement.Infrastructure.Data;

/// <summary>Maps SQL Server error numbers to the exceptions the API understands.</summary>
public static class SqlErrorTranslator
{
    // Raised with THROW by the stored procedures; their messages are safe to show.
    public const int InvalidInput = 50400;
    public const int NotFound = 50404;
    public const int Conflict = 50409;

    private const byte FatalSeverity = 20;

    // Timeout, network failures, database or login not available, and Azure SQL throttling.
    private static readonly HashSet<int> UnavailableErrors =
    [
        -2, -1, 2, 26, 40, 53, 64, 121, 233, 258, 4060, 10053, 10054, 10060, 10061, 11001,
        18456, 40197, 40501, 40613, 49918, 49919, 49920,
    ];

    /// <param name="error">The parts of the error that decide the translation.</param>
    /// <param name="source">The original exception, kept as the inner exception.</param>
    /// <returns>The translated exception, or null when the error is unexpected.</returns>
    public static ShipManagementException? Translate(SqlErrorInfo error, Exception? source) =>
        error.Number switch
        {
            InvalidInput => new InvalidInputException(error.Message, source),
            NotFound => new NotFoundException(error.Message, source),
            Conflict => new ConflictException(error.Message, source),
            _ when error.Severity >= FatalSeverity || UnavailableErrors.Contains(error.Number) =>
                new DatabaseUnavailableException(source),
            _ => null,
        };
}

/// <summary>
/// The number, severity and message of a SQL Server error, taken from a SqlException, which
/// tests cannot create.
/// </summary>
/// <param name="Severity">The error class; 20 and above ends the connection.</param>
public readonly record struct SqlErrorInfo(int Number, byte Severity, string Message);
