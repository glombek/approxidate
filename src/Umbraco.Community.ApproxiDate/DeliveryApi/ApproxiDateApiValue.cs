namespace Umbraco.Community.ApproxiDate.DeliveryApi;

/// <summary>An <see cref="ApproxiDate"/> as the Delivery API returns it.</summary>
public sealed class ApproxiDateApiValue
{
    /// <summary>Creates the Delivery API form of a value.</summary>
    public ApproxiDateApiValue(ApproxiDate value)
    {
        ArgumentNullException.ThrowIfNull(value);
        From = new ApproxiDateApiPart(value.From);
        To = value.To is { } to ? new ApproxiDateApiPart(to) : null;
    }

    /// <summary>The date, or the start of the range.</summary>
    public ApproxiDateApiPart From { get; }

    /// <summary>The end of the range, or <c>null</c> for a single date.</summary>
    public ApproxiDateApiPart? To { get; }
}

/// <summary>One date in an <see cref="ApproxiDateApiValue"/>.</summary>
public sealed class ApproxiDateApiPart
{
    internal ApproxiDateApiPart(PartialDate date)
    {
        Value = date.ToEdtfString().TrimEnd('~');
        Approximate = date.IsApproximate;
    }

    /// <summary>
    /// The date in ISO 8601 form, as precise as it's known: <c>2015</c>, <c>2018-03</c>, <c>2020-07-25</c>,
    /// <c>2020-07-25T14:30</c> or <c>2020-07-25T14:30+01:00</c>.
    /// </summary>
    public string Value { get; }

    /// <summary>Whether the date is approximate (circa).</summary>
    public bool Approximate { get; }
}
