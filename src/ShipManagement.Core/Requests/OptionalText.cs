namespace ShipManagement.Core.Requests;

internal static class OptionalText
{
    /// <summary>Trims the text; blank text means none was given.</summary>
    public static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
