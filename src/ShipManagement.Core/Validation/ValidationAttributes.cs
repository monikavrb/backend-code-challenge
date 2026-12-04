using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace ShipManagement.Core.Validation;

/// <summary>One to ten letters or digits. Null is left to <see cref="RequiredAttribute"/>.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed partial class ShipCodeAttribute : ValidationAttribute
{
    public ShipCodeAttribute()
        : base("The {0} field must be 1 to 10 letters or digits.")
    {
    }

    public override bool IsValid(object? value) => value is null || (value is string text && Pattern().IsMatch(text));

    [GeneratedRegex(@"\A[A-Za-z0-9]{1,10}\z")]
    private static partial Regex Pattern();
}

/// <summary>
/// Latin letters, accented ones included, and spaces: no digits or symbols. Accented letters are
/// U+00C0 to U+024F without the two symbols there, U+00D7 (×) and U+00F7 (÷). api.User_Create
/// checks the same ranges. Null is left to <see cref="RequiredAttribute"/>.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed partial class PersonNameAttribute : ValidationAttribute
{
    public PersonNameAttribute()
        : base("The {0} field may contain only letters and spaces.")
    {
    }

    public override bool IsValid(object? value) => value is null || (value is string text && Pattern().IsMatch(text));

    [GeneratedRegex(@"\A[A-Za-zÀ-ÖØ-öø-ɏ ]*\z")]
    private static partial Regex Pattern();
}

/// <summary>
/// A start month followed by the end month of the same twelve-month year, such as 0112 or
/// 0403. Null is left to <see cref="RequiredAttribute"/>.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed partial class FiscalYearCodeAttribute : ValidationAttribute
{
    public FiscalYearCodeAttribute()
        : base("The {0} field must be a start and end month covering twelve months, for example 0112 or 0403.")
    {
    }

    public override bool IsValid(object? value)
    {
        if (value is null)
        {
            return true;
        }

        if (value is not string text || !Pattern().IsMatch(text))
        {
            return false;
        }

        var startMonth = int.Parse(text[..2]);
        var endMonth = int.Parse(text[2..]);

        return startMonth is >= 1 and <= 12 && endMonth == ((startMonth + 10) % 12) + 1;
    }

    [GeneratedRegex(@"\A[0-9]{4}\z")]
    private static partial Regex Pattern();
}

/// <summary>
/// One to ten digits, the same rule as dbo.usp_ValidateAccountNumber. Null is left to
/// <see cref="RequiredAttribute"/>.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed partial class AccountNumberAttribute : ValidationAttribute
{
    public AccountNumberAttribute()
        : base("The {0} field must be 1 to 10 digits.")
    {
    }

    public override bool IsValid(object? value) => value is null || (value is string text && Pattern().IsMatch(text));

    [GeneratedRegex(@"\A[0-9]{1,10}\z")]
    private static partial Regex Pattern();
}

/// <summary>
/// An amount that fits DECIMAL(18, 2): zero or more, with at most two decimal places. More
/// places are rejected rather than rounded, so the stored value is the one sent. Null is
/// left to <see cref="RequiredAttribute"/>.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class AmountAttribute : ValidationAttribute
{
    public const decimal Maximum = 9_999_999_999_999_999.99m;

    public AmountAttribute()
        : base("The {0} field must be zero or more, at most 9999999999999999.99, with at most two decimal places.")
    {
    }

    public override bool IsValid(object? value) =>
        value is null || (value is decimal amount && amount is >= 0 and <= Maximum && amount == Math.Round(amount, 2));
}

/// <summary>An accounting period as yyyy-MM. Null is left to <see cref="RequiredAttribute"/>.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class AccountPeriodAttribute : ValidationAttribute
{
    public AccountPeriodAttribute()
        : base("The {0} field must be a month in the format yyyy-MM, for example 2025-07.")
    {
    }

    public override bool IsValid(object? value) =>
        value is null || (value is string text && AccountPeriod.TryParse(text, out _));
}
