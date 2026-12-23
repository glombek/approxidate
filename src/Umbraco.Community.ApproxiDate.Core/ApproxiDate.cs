using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

namespace Umbraco.Community.ApproxiDate;

/// <summary>
/// An approximate date: a single <see cref="PartialDate"/>, or a range between two of them.
/// </summary>
public sealed partial record ApproxiDate : IComparable<ApproxiDate>, IComparable
{
    /// <summary>Creates a single date, or a range if <paramref name="to"/> is given.</summary>
    /// <exception cref="ArgumentException"><paramref name="to"/> is over before <paramref name="from"/> starts.</exception>
    public ApproxiDate(PartialDate from, PartialDate? to = null)
    {
        if (to is { } end && end.EndsBefore(from))
        {
            throw new ArgumentException("The end of a range can't be before its start.", nameof(to));
        }

        From = from;
        To = to;
    }

    /// <summary>The date, or the start of the range.</summary>
    public PartialDate From { get; }

    /// <summary>The end of the range, or <c>null</c> for a single date.</summary>
    public PartialDate? To { get; }

    /// <summary>Whether this is a range.</summary>
    [MemberNotNullWhen(true, nameof(To))]
    public bool IsRange => To is not null;

    /// <summary>Converts a single date.</summary>
    public static implicit operator ApproxiDate(PartialDate value) => new(value);

    /// <summary>The first day covered, e.g. 1 March 2018 for "March 2018".</summary>
    /// <remarks>
    /// This is the date as written, in the start's own offset. In a range across the date line it can be the day after
    /// <see cref="GetEndDate"/>. Use <see cref="GetStart"/> to compare moments.
    /// </remarks>
    public DateOnly GetStartDate() => From.GetStartDate();

    /// <summary>The last day covered, e.g. 31 August 2018 for "March 2018 – August 2018".</summary>
    /// <remarks>
    /// This is the date as written, in the end's own offset. In a range across the date line it can be the day before
    /// <see cref="GetStartDate"/>. Use <see cref="GetEnd"/> to compare moments.
    /// </remarks>
    public DateOnly GetEndDate() => (To ?? From).GetEndDate();

    /// <summary>The first moment covered.</summary>
    /// <inheritdoc cref="PartialDate.GetStart" />
    public DateTimeOffset GetStart(TimeZoneInfo zone) => From.GetStart(zone);

    /// <summary>The last moment covered.</summary>
    /// <inheritdoc cref="PartialDate.GetEnd" />
    public DateTimeOffset GetEnd(TimeZoneInfo zone) => (To ?? From).GetEnd(zone);

    /// <summary>Whether the day is within this date or range, ignoring any times.</summary>
    public bool Contains(DateOnly date)
    {
        var (first, last) = GetDays();
        return date >= first && date <= last;
    }

    /// <summary>Whether the two share at least one day, ignoring any times.</summary>
    public bool Overlaps(ApproxiDate other)
    {
        ArgumentNullException.ThrowIfNull(other);
        var (first, last) = GetDays();
        var (otherFirst, otherLast) = other.GetDays();
        return first <= otherLast && otherFirst <= last;
    }

    // The local dates of a range across the date line can go backwards, even though the moments don't.
    internal (DateOnly First, DateOnly Last) GetDays()
    {
        var (start, end) = (GetStartDate(), GetEndDate());
        return start <= end ? (start, end) : (end, start);
    }

    /// <summary>
    /// Compares <see cref="From"/>, then <see cref="To"/>, with a single date before a range that starts with it.
    /// </summary>
    public int CompareTo(ApproxiDate? other)
    {
        if (other is null)
        {
            return 1;
        }

        var result = From.CompareTo(other.From);
        return result == 0 ? Nullable.Compare(To, other.To) : result;
    }

    /// <inheritdoc />
    int IComparable.CompareTo(object? obj) => obj is null or ApproxiDate
        ? CompareTo((ApproxiDate?)obj)
        : throw new ArgumentException($"Must be an {nameof(ApproxiDate)}.", nameof(obj));

    /// <summary>The EDTF form: <c>2015~</c> for a single date, or <c>2015~/2018</c> for a range.</summary>
    public string ToEdtfString() => To is { } to ? $"{From.ToEdtfString()}/{to.ToEdtfString()}" : From.ToEdtfString();

    /// <summary>The JSON stored in the database: an array of one or two dates, e.g. <c>["2015~","2018"]</c>.</summary>
    public string ToJson()
    {
        // The parts only ever contain characters that need no escaping.
        return To is { } to ? $"[\"{From.ToEdtfString()}\",\"{to.ToEdtfString()}\"]" : $"[\"{From.ToEdtfString()}\"]";
    }

    /// <summary>Tries to read the JSON that <see cref="ToJson"/> returns.</summary>
    /// <param name="json">The JSON. Nothing, <c>null</c> and <c>[]</c> are valid, and mean there's no value.</param>
    /// <param name="value">The date, or <c>null</c> if there's no value or it isn't valid.</param>
    /// <returns><c>false</c> if the JSON isn't valid.</returns>
    public static bool TryParseJson(string? json, out ApproxiDate? value) => TryParseJson(json, out value, out ApproxiDateError? _);

    /// <inheritdoc cref="TryParseJson(string, out ApproxiDate)" />
    /// <param name="json">The JSON. Nothing, <c>null</c> and <c>[]</c> are valid, and mean there's no value.</param>
    /// <param name="value">The date, or <c>null</c> if there's no value or it isn't valid.</param>
    /// <param name="error">What's wrong with the JSON, in English, or <c>null</c> if it's valid.</param>
    public static bool TryParseJson(string? json, out ApproxiDate? value, [NotNullWhen(false)] out string? error)
    {
        var isValid = TryParseJson(json, out value, out ApproxiDateError? reason);
        error = reason?.ToString();
        return isValid;
    }

    internal static bool TryParseJson(string? json, out ApproxiDate? value, [NotNullWhen(false)] out ApproxiDateError? error)
    {
        value = null;
        error = null;
        if (string.IsNullOrWhiteSpace(json))
        {
            return true;
        }

        string?[]? parts;
        try
        {
            parts = JsonSerializer.Deserialize<string?[]>(json);
        }
        catch (JsonException)
        {
            error = new(ApproxiDateErrorKind.NotAList);
            return false;
        }

        if (parts is null or [])
        {
            return true;
        }

        if (parts.Length > 2)
        {
            error = new(ApproxiDateErrorKind.TooManyDates);
            return false;
        }

        var dates = new PartialDate[parts.Length];
        for (var i = 0; i < parts.Length; i++)
        {
            if (!PartialDate.TryParse(parts[i], out dates[i]))
            {
                error = new(ApproxiDateErrorKind.InvalidDate, parts[i]);
                return false;
            }
        }

        if (dates.Length == 2 && dates[1].EndsBefore(dates[0]))
        {
            error = new(ApproxiDateErrorKind.EndsBeforeStart);
            return false;
        }

        value = new ApproxiDate(dates[0], dates.Length == 2 ? dates[1] : null);
        return true;
    }
}
