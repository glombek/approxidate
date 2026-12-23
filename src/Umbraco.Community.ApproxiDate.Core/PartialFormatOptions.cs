using System.Globalization;

namespace Umbraco.Community.ApproxiDate;

/// <summary>What to do when a format asks for a part of the date that isn't known.</summary>
public enum MissingPartHandling
{
    /// <summary>Leave it out, with the separator next to it: <c>dd/MM/yyyy</c> gives <c>03/2018</c>.</summary>
    Strip,

    /// <summary>Show <c>--</c> in its place: <c>dd/MM/yyyy</c> gives <c>--/03/2018</c>.</summary>
    Placeholder,

    /// <summary>Throw a <see cref="FormatException"/>.</summary>
    Throw,
}

/// <summary>Options for formatting a <see cref="PartialDate"/> or an <see cref="ApproxiDate"/>.</summary>
public sealed record PartialFormatOptions
{
    /// <summary>The options used when none are given.</summary>
    public static PartialFormatOptions Default { get; } = new();

    /// <summary>What to do with parts that aren't known.</summary>
    public MissingPartHandling Missing { get; init; } = MissingPartHandling.Strip;

    /// <summary>
    /// How to write an approximate date, with <c>{0}</c> for the date, e.g. <c>about {0}</c>. By default this is
    /// <c>null</c>, which uses the translation for the culture, or <c>c. {0}</c> if there isn't one.
    /// </summary>
    /// <exception cref="ArgumentException">The format doesn't contain <c>{0}</c>.</exception>
    public string? ApproximateFormat
    {
        get;
        init => field = value is null || value.Contains(DateToken, StringComparison.Ordinal)
            ? value
            : throw new ArgumentException($"The format must contain {DateToken}, or the date would be lost.", nameof(value));
    }

    internal const string DateToken = "{0}";

    /// <summary>
    /// Finds the translated format for a culture, given whether the text shows a day. The Umbraco package sets this at
    /// startup, as templates format dates without access to its services.
    /// </summary>
    internal static Func<CultureInfo, bool, string?>? FindApproximateFormat { get; set; }

    internal string FormatApproximate(string date, bool showsDay, IFormatProvider? provider)
    {
        var culture = provider switch
        {
            null => CultureInfo.CurrentCulture,
            CultureInfo info => info,
            _ => CultureInfo.InvariantCulture,
        };
        var format = ApproximateFormat ?? FindApproximateFormat?.Invoke(culture, showsDay) ?? $"c. {DateToken}";
        return format.Replace(DateToken, date, StringComparison.Ordinal);
    }
}
