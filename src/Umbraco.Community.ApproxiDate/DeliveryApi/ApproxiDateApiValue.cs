using System.Globalization;

namespace Umbraco.Community.ApproxiDate.DeliveryApi;

/// <summary>An <see cref="ApproxiDate"/> as the Delivery API returns it.</summary>
/// <remarks>
/// The formatted text is worked out each time it's read, not stored. Umbraco caches this object, and any block it's in,
/// without regard to the requested language if the content doesn't vary by language.
/// </remarks>
public sealed class ApproxiDateApiValue
{
    private readonly ApproxiDate _value;
    private readonly Func<CultureInfo> _getCulture;

    /// <summary>Creates the Delivery API form of a value.</summary>
    /// <param name="value">The value.</param>
    /// <param name="getCulture">Gets the culture to format in. Called each time the formatted text is read.</param>
    public ApproxiDateApiValue(ApproxiDate value, Func<CultureInfo> getCulture)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(getCulture);
        _value = value;
        _getCulture = getCulture;
        From = new ApproxiDateApiPart(value.From, getCulture);
        To = value.To is { } to ? new ApproxiDateApiPart(to, getCulture) : null;
        (Start, End) = value.GetDays();
    }

    /// <summary>The date, or the start of the range.</summary>
    public ApproxiDateApiPart From { get; }

    /// <summary>The end of the range, or <c>null</c> for a single date.</summary>
    public ApproxiDateApiPart? To { get; }

    /// <summary>The first day covered, e.g. <c>1680-05-01</c> for May 1680. An approximate date isn't widened.</summary>
    public DateOnly Start { get; }

    /// <summary>The last day covered, e.g. <c>1680-05-31</c> for May 1680. An approximate date isn't widened.</summary>
    public DateOnly End { get; }

    /// <summary>The whole date or range as text in the requested language, e.g. "c. 2015 – 2018".</summary>
    public string Formatted => _value.ToString(null, _getCulture());
}

/// <summary>One date in an <see cref="ApproxiDateApiValue"/>.</summary>
public sealed class ApproxiDateApiPart
{
    private readonly PartialDate _date;
    private readonly Func<CultureInfo> _getCulture;

    internal ApproxiDateApiPart(PartialDate date, Func<CultureInfo> getCulture)
    {
        _date = date;
        _getCulture = getCulture;
        Value = date.ToEdtfString().TrimEnd('~');
        Specificity = date.Specificity.ToString().ToLowerInvariant();
        Approximate = date.IsApproximate;
    }

    /// <summary>
    /// The date in ISO 8601 form, as precise as it's known: <c>2015</c>, <c>2018-03</c>, <c>2020-07-25</c>,
    /// <c>2020-07-25T14:30</c> or <c>2020-07-25T14:30+01:00</c>.
    /// </summary>
    public string Value { get; }

    /// <summary>How much of the date is known: <c>year</c>, <c>month</c>, <c>day</c> or <c>time</c>.</summary>
    public string Specificity { get; }

    /// <summary>Whether the date is approximate (circa).</summary>
    public bool Approximate { get; }

    /// <summary>This date as text in the requested language, e.g. "c. 2015".</summary>
    public string Formatted => _date.ToString(null, _getCulture());
}
