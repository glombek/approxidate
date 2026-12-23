using System.Globalization;

namespace Umbraco.Community.ApproxiDate;

public readonly partial struct PartialDate
{
    /// <summary>
    /// The stored form, based on EDTF: <c>2015</c>, <c>2018-03</c>, <c>2020-07-25</c>, <c>2020-07-25T14:30</c> or
    /// <c>2020-07-25T14:30+01:00</c>, with <c>~</c> on the end if approximate. Doesn't depend on the culture.
    /// </summary>
    public string ToEdtfString()
    {
        var result = Year.ToString("0000", CultureInfo.InvariantCulture);
        if (Month is { } month)
        {
            result += month.ToString("'-'00", CultureInfo.InvariantCulture);
        }

        if (Day is { } day)
        {
            result += day.ToString("'-'00", CultureInfo.InvariantCulture);
        }

        if (Time is { } time)
        {
            var hasSeconds = time.Ticks % TimeSpan.TicksPerMinute != 0;
            result += time.ToString(hasSeconds ? "'T'HH':'mm':'ss.FFFFFFF" : "'T'HH':'mm", CultureInfo.InvariantCulture);
        }

        if (Offset is { } offset)
        {
            result += offset == TimeSpan.Zero
                ? "Z"
                : (offset < TimeSpan.Zero ? "-" : "+") + offset.ToString("hh':'mm", CultureInfo.InvariantCulture);
        }

        return IsApproximate ? result + "~" : result;
    }

    /// <summary>Parses the form that <see cref="ToEdtfString"/> returns.</summary>
    /// <exception cref="FormatException">The text isn't in that form, or there's no such date.</exception>
    public static PartialDate Parse(string s)
    {
        ArgumentNullException.ThrowIfNull(s);
        return Parse(s.AsSpan(), null);
    }

    /// <inheritdoc cref="Parse(string)" />
    /// <param name="s">The text to parse.</param>
    /// <param name="provider">Ignored, as the form doesn't depend on the culture.</param>
    public static PartialDate Parse(string s, IFormatProvider? provider) => Parse(s);

    /// <inheritdoc cref="Parse(string, IFormatProvider)" />
    public static PartialDate Parse(ReadOnlySpan<char> s, IFormatProvider? provider) =>
        TryParse(s, provider, out var result)
            ? result
            : throw new FormatException($"'{s}' isn't a valid partial date. Use a form like 2015, 2018-03, 2020-07-25 or 2020-07-25T14:30+01:00, with ~ on the end if approximate.");

    /// <summary>Tries to parse the form that <see cref="ToEdtfString"/> returns.</summary>
    public static bool TryParse(string? s, out PartialDate result) => TryParse(s.AsSpan(), null, out result);

    /// <inheritdoc cref="TryParse(string, out PartialDate)" />
    /// <param name="s">The text to parse.</param>
    /// <param name="provider">Ignored, as the form doesn't depend on the culture.</param>
    /// <param name="result">The parsed date.</param>
    public static bool TryParse(string? s, IFormatProvider? provider, out PartialDate result) => TryParse(s.AsSpan(), provider, out result);

    /// <inheritdoc cref="TryParse(string, IFormatProvider, out PartialDate)" />
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out PartialDate result)
    {
        result = default;

        var isApproximate = s.EndsWith("~");
        if (isApproximate)
        {
            s = s[..^1];
        }

        int? month = null;
        int? day = null;
        TimeOnly? time = null;
        TimeSpan? offset = null;

        if (!TryReadDigits(ref s, 4, out var year) || year == 0)
        {
            return false;
        }

        if (TryReadChar(ref s, '-'))
        {
            if (!TryReadDigits(ref s, 2, out var m) || m is < 1 or > 12)
            {
                return false;
            }

            month = m;

            if (TryReadChar(ref s, '-'))
            {
                if (!TryReadDigits(ref s, 2, out var d) || d < 1 || d > DateTime.DaysInMonth(year, m))
                {
                    return false;
                }

                day = d;

                if (TryReadChar(ref s, 'T'))
                {
                    if (!TryReadTime(ref s, out var t) || !TryReadOffset(ref s, out offset))
                    {
                        return false;
                    }

                    time = t;

                    // The moment has to fit in a DateTimeOffset, which matters on the first and last days it supports.
                    var utcTicks = new DateOnly(year, m, d).ToDateTime(t).Ticks - (offset?.Ticks ?? 0);
                    if (utcTicks < DateTime.MinValue.Ticks || utcTicks > DateTime.MaxValue.Ticks)
                    {
                        return false;
                    }
                }
            }
        }

        if (!s.IsEmpty)
        {
            return false;
        }

        result = new PartialDate(year, month, day, time, offset, isApproximate);
        return true;
    }

    private static bool TryReadTime(ref ReadOnlySpan<char> s, out TimeOnly time)
    {
        time = default;
        if (!TryReadDigits(ref s, 2, out var hour) || hour > 23
            || !TryReadChar(ref s, ':')
            || !TryReadDigits(ref s, 2, out var minute) || minute > 59)
        {
            return false;
        }

        var second = 0;
        var fractionTicks = 0;
        if (TryReadChar(ref s, ':'))
        {
            if (!TryReadDigits(ref s, 2, out second) || second > 59)
            {
                return false;
            }

            if (TryReadChar(ref s, '.'))
            {
                // Seven digits is one tick, the most precise .NET can store.
                var length = 0;
                while (length < s.Length && char.IsAsciiDigit(s[length]))
                {
                    length++;
                }

                if (length is < 1 or > 7 || !TryReadDigits(ref s, length, out fractionTicks))
                {
                    return false;
                }

                for (; length < 7; length++)
                {
                    fractionTicks *= 10;
                }
            }
        }

        time = new TimeOnly(new TimeSpan(hour, minute, second).Ticks + fractionTicks);
        return true;
    }

    private static bool TryReadOffset(ref ReadOnlySpan<char> s, out TimeSpan? offset)
    {
        offset = null;
        if (s.IsEmpty)
        {
            return true;
        }

        if (TryReadChar(ref s, 'Z'))
        {
            offset = TimeSpan.Zero;
            return true;
        }

        var isNegative = s[0] == '-';
        if (!(isNegative || s[0] == '+'))
        {
            return false;
        }

        s = s[1..];
        if (!TryReadDigits(ref s, 2, out var hours)
            || !TryReadChar(ref s, ':')
            || !TryReadDigits(ref s, 2, out var minutes) || minutes > 59)
        {
            return false;
        }

        var value = new TimeSpan(hours, minutes, 0);

        // ISO 8601 doesn't allow -00:00, and RFC 3339 uses it to mean "unknown", so it's too unclear to accept.
        if (value > TimeSpan.FromHours(14) || (isNegative && value == TimeSpan.Zero))
        {
            return false;
        }

        offset = isNegative ? -value : value;
        return true;
    }

    private static bool TryReadChar(ref ReadOnlySpan<char> s, char expected)
    {
        if (s.IsEmpty || s[0] != expected)
        {
            return false;
        }

        s = s[1..];
        return true;
    }

    private static bool TryReadDigits(ref ReadOnlySpan<char> s, int count, out int value)
    {
        value = 0;
        if (s.Length < count)
        {
            return false;
        }

        foreach (var c in s[..count])
        {
            if (!char.IsAsciiDigit(c))
            {
                return false;
            }

            value = (value * 10) + (c - '0');
        }

        s = s[count..];
        return true;
    }
}
