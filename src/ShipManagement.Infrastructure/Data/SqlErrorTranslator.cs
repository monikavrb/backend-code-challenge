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

    /// <returns>The translated exception, or null when the error is unexpected.</returns>
    public static ShipManagementException? Translate(int number, byte severity, string message, Exception? source) =>
        number switch
        {
            InvalidInput => new InvalidInputException(message, source),
            NotFound => new NotFoundException(message, source),
            Conflict => new ConflictException(message, source),
            _ when severity >= FatalSeverity || UnavailableErrors.Contains(number) =>
                new DatabaseUnavailableException(source),
            _ => null,
        };
}
