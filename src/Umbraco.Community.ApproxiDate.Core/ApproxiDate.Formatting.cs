namespace Umbraco.Community.ApproxiDate;

public sealed partial record ApproxiDate : IFormattable
{
    /// <summary>
    /// The date or range as text for people, in the current culture, e.g. "c. 2015 – 2018". Use <see cref="ToJson"/> or
    /// <see cref="ToEdtfString"/> for a form that doesn't depend on the culture.
    /// </summary>
    public override string ToString() => ToString(null, null);

    /// <summary>
    /// Formats each date with a .NET date format string, leaving out any parts that aren't known: <c>MMM yyyy</c> gives
    /// <c>Mar 2018 – Aug 2018</c>.
    /// </summary>
    /// <param name="format">A format that <see cref="PartialDate.ToString(string, IFormatProvider)"/> accepts.</param>
    /// <param name="formatProvider">The culture, or <c>null</c> for the current one.</param>
    public string ToString(string? format, IFormatProvider? formatProvider = null) => ToString(format, formatProvider, PartialFormatOptions.Default);

    /// <inheritdoc cref="ToString(string, IFormatProvider)" />
    /// <param name="format">A format that <see cref="PartialDate.ToString(string, IFormatProvider)"/> accepts.</param>
    /// <param name="formatProvider">The culture, or <c>null</c> for the current one.</param>
    /// <param name="options">What to do with missing parts, and how to mark an approximate date.</param>
    public string ToString(string? format, IFormatProvider? formatProvider, PartialFormatOptions options)
    {
        if (format is "O" or "o")
        {
            return ToEdtfString();
        }

        var from = From.ToString(format, formatProvider, options);
        var to = To?.ToString(format, formatProvider, options);
        return string.IsNullOrEmpty(to) ? from
            : from.Length == 0 ? to
            : $"{from} – {to}";
    }
}
