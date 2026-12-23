using System.Globalization;

namespace Umbraco.Community.ApproxiDate;

/// <summary>Options for writing an <see cref="ApproxiAge"/> as text.</summary>
/// <remarks>
/// Each text has <c>{0}</c> for the number, which can be a range such as "7–8". Any that aren't set come from the
/// package's translations for the culture, or are in English if the culture doesn't have all of them.
/// </remarks>
public sealed record AgeFormatOptions
{
    internal const string Year = "ageYear";
    internal const string Years = "ageYears";
    internal const string Month = "ageMonth";
    internal const string Months = "ageMonths";
    internal const string Approximate = "ageApproximate";

    /// <summary>The keys of all the words, which are translated together.</summary>
    internal static readonly string[] Keys = [Year, Years, Month, Months, Approximate];

    private static readonly Dictionary<string, string> English = new()
    {
        [Year] = "{0} year",
        [Years] = "{0} years",
        [Month] = "{0} month",
        [Months] = "{0} months",
        [Approximate] = "about {0}",
    };

    /// <summary>The options used when none are given.</summary>
    public static AgeFormatOptions Default { get; } = new();

    /// <summary>Ages under this many years are shown in months. Defaults to 2. Use 0 to always show years.</summary>
    public int MonthsUnder { get; init; } = 2;

    /// <summary>Exactly one year, e.g. <c>{0} year</c>.</summary>
    public string? YearFormat { get; init => field = Check(value); }

    /// <summary>Any other number of years, or a range of them, e.g. <c>{0} years</c>.</summary>
    public string? YearsFormat { get; init => field = Check(value); }

    /// <summary>Exactly one month, e.g. <c>{0} month</c>.</summary>
    public string? MonthFormat { get; init => field = Check(value); }

    /// <summary>Any other number of months, or a range of them, e.g. <c>{0} months</c>.</summary>
    public string? MonthsFormat { get; init => field = Check(value); }

    /// <summary>An approximate age, with <c>{0}</c> for the age, e.g. <c>about {0}</c>.</summary>
    public string? ApproximateFormat { get; init => field = Check(value); }

    /// <summary>
    /// Finds the translated text for a culture, given its key, such as <c>ageYears</c>. The Umbraco package sets this at
    /// startup, as templates format ages without access to its services.
    /// </summary>
    internal static Func<CultureInfo, string, string?>? FindFormat { get; set; }

    internal string GetFormat(string key, CultureInfo culture) => key switch
    {
        Year => YearFormat,
        Years => YearsFormat,
        Month => MonthFormat,
        Months => MonthsFormat,
        _ => ApproximateFormat,
    } ?? FindFormat?.Invoke(culture, key) ?? English[key];

    private static string? Check(string? value) => value is null || value.Contains(PartialFormatOptions.DateToken, StringComparison.Ordinal)
        ? value
        : throw new ArgumentException($"The format must contain {PartialFormatOptions.DateToken}, or the number would be lost.", nameof(value));
}
