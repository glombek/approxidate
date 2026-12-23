using System.Globalization;

namespace Umbraco.Community.ApproxiDate;

/// <summary>
/// An age worked out from an <see cref="ApproxiDate"/>, as a range of whole years and months that covers every age it
/// could be, as the date may be partial or a range.
/// </summary>
/// <param name="MinYears">The fewest whole years it can be.</param>
/// <param name="MaxYears">The most whole years it can be. The same as <paramref name="MinYears"/> if the age is known.</param>
/// <param name="MinMonths">The fewest whole months it can be.</param>
/// <param name="MaxMonths">The most whole months it can be.</param>
/// <param name="IsApproximate">Whether either date is approximate (circa).</param>
public readonly record struct ApproxiAge(int MinYears, int MaxYears, int MinMonths, int MaxMonths, bool IsApproximate) : IFormattable
{
    /// <summary>Whether the age is known to the year, rather than being a range.</summary>
    public bool IsExact => MinYears == MaxYears;

    /// <summary>The age as text for people, in the current culture, e.g. "8 years", "about 7–8 years" or "18 months".</summary>
    public override string ToString() => ToString(null, AgeFormatOptions.Default);

    /// <summary>The age as text for people, e.g. "8 years", "about 7–8 years" or "18 months".</summary>
    /// <param name="formatProvider">
    /// The culture, or <c>null</c> for the current one. The words come from the package's translations for it, or are in
    /// English. Any other provider formats the numbers, and the words are in the current culture.
    /// </param>
    public string ToString(IFormatProvider? formatProvider) => ToString(formatProvider, AgeFormatOptions.Default);

    /// <inheritdoc cref="ToString(IFormatProvider)" />
    /// <param name="formatProvider">
    /// The culture, or <c>null</c> for the current one. The words come from the package's translations for it, or are in
    /// English. Any other provider formats the numbers, and the words are in the current culture.
    /// </param>
    /// <param name="options">The words to use, and when to show months.</param>
    public string ToString(IFormatProvider? formatProvider, AgeFormatOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        // The words need a language, which a provider such as a NumberFormatInfo doesn't have.
        var culture = formatProvider as CultureInfo ?? CultureInfo.CurrentCulture;

        var inMonths = MaxMonths < 12 * options.MonthsUnder;
        var (min, max) = inMonths ? (MinMonths, MaxMonths) : (MinYears, MaxYears);
        var number = min == max
            ? max.ToString(formatProvider)
            : $"{min.ToString(formatProvider)}–{max.ToString(formatProvider)}";
        var isOne = min == max && max == 1;
        var text = options.GetFormat(inMonths ? (isOne ? AgeFormatOptions.Month : AgeFormatOptions.Months) : isOne ? AgeFormatOptions.Year : AgeFormatOptions.Years, culture)
            .Replace(PartialFormatOptions.DateToken, number, StringComparison.Ordinal);
        return IsApproximate
            ? options.GetFormat(AgeFormatOptions.Approximate, culture).Replace(PartialFormatOptions.DateToken, text, StringComparison.Ordinal)
            : text;
    }

    /// <inheritdoc />
    /// <exception cref="FormatException">A format is given. Ages don't have any.</exception>
    string IFormattable.ToString(string? format, IFormatProvider? formatProvider) => string.IsNullOrEmpty(format)
        ? ToString(formatProvider)
        : throw new FormatException("An age has no formats. Use AgeFormatOptions to change its text.");
}
