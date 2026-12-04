using System.Globalization;

namespace ShipManagement.Core.Validation;

/// <summary>Converts between yyyy-MM text and the first day of the month.</summary>
public static class AccountPeriod
{
    public const string Format = "yyyy-MM";

    // Fiscal years can start in the previous calendar year, so very small years are not valid.
    private const int MinimumYear = 1900;

    public static bool TryParse(string? text, out DateOnly period) =>
        DateOnly.TryParseExact(text, Format, CultureInfo.InvariantCulture, DateTimeStyles.None, out period)
        && period.Year >= MinimumYear;

    public static DateOnly Parse(string text) =>
        TryParse(text, out var period)
            ? period
            : throw new FormatException($"'{text}' is not a valid accounting period.");

    public static string ToText(DateOnly period) => period.ToString(Format, CultureInfo.InvariantCulture);
}
