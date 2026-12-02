namespace ShipManagement.Core.Exceptions;

/// <summary>Base type for expected failures. The message is safe to return to the caller.</summary>
public abstract class ShipManagementException(string message, Exception? innerException = null)
    : Exception(message, innerException);

public sealed class InvalidInputException(string message, Exception? innerException = null)
    : ShipManagementException(message, innerException);

public sealed class NotFoundException(string message, Exception? innerException = null)
    : ShipManagementException(message, innerException);

public sealed class ConflictException(string message, Exception? innerException = null)
    : ShipManagementException(message, innerException);

public sealed class DatabaseUnavailableException(Exception? innerException = null)
    : ShipManagementException("The database is temporarily unavailable.", innerException);
