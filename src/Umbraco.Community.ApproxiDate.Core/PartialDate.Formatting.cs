namespace Umbraco.Community.ApproxiDate;

public readonly partial struct PartialDate : ISpanFormattable
{
    /// <summary>
    /// The date as text for people, in the current culture, e.g. "c. 2015", "March 2018" or "25 July 2020 14:30". Use
    /// <see cref="ToEdtfString"/> for text that can be parsed again.
    /// </summary>
    public override string ToString() => ToString(null, null);

    /// <summary>
    /// Formats with a .NET date format string, leaving out any parts that aren't known: <c>dd/MM/yyyy</c> gives
    /// <c>03/2018</c> for March 2018.
    /// </summary>
    /// <param name="format">
    /// A custom format, or any standard format apart from <c>R</c>, <c>u</c> and <c>U</c>. <c>O</c> gives the same as
    /// <see cref="ToEdtfString"/>.
    /// </param>
    /// <param name="formatProvider">The culture, or <c>null</c> for the current one.</param>
    public string ToString(string? format, IFormatProvider? formatProvider = null) => ToString(format, formatProvider, PartialFormatOptions.Default);

    /// <inheritdoc cref="ToString(string, IFormatProvider)" />
    /// <param name="format">
    /// A custom format, or any standard format apart from <c>R</c>, <c>u</c> and <c>U</c>. <c>O</c> gives the same as
    /// <see cref="ToEdtfString"/>.
    /// </param>
    /// <param name="formatProvider">The culture, or <c>null</c> for the current one.</param>
    /// <param name="options">What to do with missing parts, and how to mark an approximate date.</param>
    public string ToString(string? format, IFormatProvider? formatProvider, PartialFormatOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return PartialDateFormatter.Format(this, format, formatProvider, options);
    }

    /// <inheritdoc />
    bool ISpanFormattable.TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
    {
        var text = ToString(format.ToString(), provider);
        var fits = text.TryCopyTo(destination);
        charsWritten = fits ? text.Length : 0;
        return fits;
    }
}
