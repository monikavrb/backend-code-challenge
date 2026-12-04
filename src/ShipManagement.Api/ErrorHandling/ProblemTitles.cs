namespace ShipManagement.Api.ErrorHandling;

/// <summary>
/// The title of each kind of problem response. A title is the same every time its kind occurs;
/// the detail says what went wrong in that request.
/// </summary>
public static class ProblemTitles
{
    public const string InvalidRequest = "Invalid request";
    public const string Unauthorized = "Unauthorized";
    public const string NotFound = "Not found";
    public const string Conflict = "Conflict";
    public const string ServerError = "Server error";
    public const string ServiceUnavailable = "Service unavailable";
}
