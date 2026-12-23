using System.Diagnostics.CodeAnalysis;

namespace Umbraco.Community.ApproxiDate;

/// <summary>
/// A date where only the year has to be known. It can also have a month, day, time and UTC offset, and be marked
/// as approximate (circa).
/// </summary>
/// <remarks>
/// <para>Dates are Gregorian, in the years 1 to 9999. <c>default</c> is the year 1.</para>
/// <para>A missing part is never filled in silently, so a time without an offset stays that way.</para>
/// </remarks>
public readonly partial struct PartialDate : IEquatable<PartialDate>, IComparable<PartialDate>, IComparable, ISpanParsable<PartialDate>
{
    // A struct's default is all zeros, so this is stored relative to year 1 to make that a valid date.
    private readonly int _yearsAfterYearOne;

    private PartialDate(int year, int? month, int? day, TimeOnly? time, TimeSpan? offset, bool isApproximate)
    {
        _yearsAfterYearOne = year - 1;
        Month = month;
        Day = day;
        Time = time;
        Offset = offset;
        IsApproximate = isApproximate;
    }

    /// <summary>The year.</summary>
    public int Year => _yearsAfterYearOne + 1;

    /// <summary>The month (1 to 12), or <c>null</c> if it isn't known.</summary>
    public int? Month { get; }

    /// <summary>The day of the month, or <c>null</c> if it isn't known.</summary>
    public int? Day { get; }

    /// <summary>The local time, or <c>null</c> if it isn't known.</summary>
    public TimeOnly? Time { get; }

    /// <summary>The offset from UTC, or <c>null</c> if it isn't known. Only a value with a time can have an offset.</summary>
    public TimeSpan? Offset { get; }

    /// <summary>Whether the date is approximate (circa).</summary>
    public bool IsApproximate { get; }

    /// <summary>How precise the date is.</summary>
    public DateSpecificity Specificity =>
        Time is not null ? DateSpecificity.Time
        : Day is not null ? DateSpecificity.Day
        : Month is not null ? DateSpecificity.Month
        : DateSpecificity.Year;

    /// <summary>Creates a date where only the year is known.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The year isn't between 1 and 9999.</exception>
    public static PartialDate FromYear(int year)
    {
        _ = new DateOnly(year, 1, 1);
        return new PartialDate(year, null, null, null, null, false);
    }

    /// <summary>Creates a date where the year and month are known.</summary>
    /// <exception cref="ArgumentOutOfRangeException">There's no such month.</exception>
    public static PartialDate FromMonth(int year, int month)
    {
        _ = new DateOnly(year, month, 1);
        return new PartialDate(year, month, null, null, null, false);
    }

    /// <summary>Creates a date where the year, month and day are known.</summary>
    /// <exception cref="ArgumentOutOfRangeException">There's no such day.</exception>
    public static PartialDate FromDay(int year, int month, int day) => new DateOnly(year, month, day);

    /// <summary>
    /// Creates a date and time with an unknown offset. The <see cref="DateTime.Kind"/> is ignored: if the offset is
    /// known, convert from a <see cref="DateTimeOffset"/> instead.
    /// </summary>
    public static PartialDate FromDateTime(DateTime value) =>
        new(value.Year, value.Month, value.Day, TimeOnly.FromDateTime(value), null, false);

    /// <summary>Converts a full date.</summary>
    public static implicit operator PartialDate(DateOnly value) =>
        new(value.Year, value.Month, value.Day, null, null, false);

    /// <summary>Converts an exact moment, keeping its offset.</summary>
    public static implicit operator PartialDate(DateTimeOffset value) =>
        new(value.Year, value.Month, value.Day, TimeOnly.FromDateTime(value.DateTime), value.Offset, false);

    /// <summary>Returns the same date, marked as approximate (circa).</summary>
    public PartialDate Approximately() => new(Year, Month, Day, Time, Offset, true);

    /// <summary>The first day covered, e.g. 1 March 2018 for "March 2018".</summary>
    public DateOnly GetStartDate() => new(Year, Month ?? 1, Day ?? 1);

    /// <summary>The last day covered, e.g. 31 March 2018 for "March 2018".</summary>
    public DateOnly GetEndDate()
    {
        var month = Month ?? 12;
        return new DateOnly(Year, month, Day ?? DateTime.DaysInMonth(Year, month));
    }

    /// <summary>
    /// The first moment covered. A value with a time starts and ends at that time.
    /// </summary>
    /// <param name="zone">The time zone to assume. Ignored if the value has its own offset.</param>
    /// <remarks>
    /// When the clocks go back and a local time happens twice, this is the first of the two. A time skipped when the
    /// clocks go forward is moved forward by the length of the gap. The result is limited to the range of
    /// <see cref="DateTimeOffset"/>.
    /// </remarks>
    public DateTimeOffset GetStart(TimeZoneInfo zone) => ToMoment(GetStartDate().ToDateTime(Time ?? TimeOnly.MinValue), zone, latest: false);

    /// <summary>
    /// The last moment covered, e.g. 23:59:59.9999999 on the last day of a month. A value with a time starts and ends at
    /// that time.
    /// </summary>
    /// <param name="zone">The time zone to assume. Ignored if the value has its own offset.</param>
    /// <remarks>
    /// When the clocks go back and a local time happens twice, this is the second of the two. A time skipped when the
    /// clocks go forward is moved forward by the length of the gap. The result is limited to the range of
    /// <see cref="DateTimeOffset"/>.
    /// </remarks>
    public DateTimeOffset GetEnd(TimeZoneInfo zone) => ToMoment(GetEndDate().ToDateTime(Time ?? TimeOnly.MaxValue), zone, latest: true);

    /// <summary>Whether the day is within this date, ignoring any time.</summary>
    public bool Contains(DateOnly date) => date >= GetStartDate() && date <= GetEndDate();

    /// <summary>Gets the date, if it's known to the day.</summary>
    public bool TryGetDateOnly(out DateOnly value)
    {
        value = Day is null ? default : GetStartDate();
        return Day is not null;
    }

    /// <summary>Gets the exact moment, if both the time and the offset are known.</summary>
    public bool TryGetDateTimeOffset(out DateTimeOffset value)
    {
        if (Time is { } time && Offset is { } offset)
        {
            value = new DateTimeOffset(GetStartDate().ToDateTime(time), offset);
            return true;
        }

        value = default;
        return false;
    }

    /// <summary>
    /// Compares by when the dates start, treating an unknown offset as UTC. Of dates that start together, the least
    /// specific comes first, then one without an offset, then the lowest offset, then an exact one before a circa one.
    /// </summary>
    public int CompareTo(PartialDate other)
    {
        var result = SortTicks.CompareTo(other.SortTicks);
        if (result == 0)
        {
            result = Specificity.CompareTo(other.Specificity);
        }

        if (result == 0)
        {
            result = Nullable.Compare(Offset, other.Offset);
        }

        return result == 0 ? IsApproximate.CompareTo(other.IsApproximate) : result;
    }

    /// <inheritdoc />
    int IComparable.CompareTo(object? obj) => obj switch
    {
        null => 1,
        PartialDate other => CompareTo(other),
        _ => throw new ArgumentException($"Must be a {nameof(PartialDate)}.", nameof(obj)),
    };

    /// <summary>
    /// Whether every part is the same, including the offset and whether it's approximate. The same moment written with
    /// two different offsets isn't equal.
    /// </summary>
    public bool Equals(PartialDate other) =>
        Year == other.Year
        && Month == other.Month
        && Day == other.Day
        && Time == other.Time
        && Offset == other.Offset
        && IsApproximate == other.IsApproximate;

    /// <inheritdoc />
    public override bool Equals([NotNullWhen(true)] object? obj) => obj is PartialDate other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode() => HashCode.Combine(Year, Month, Day, Time, Offset, IsApproximate);

    /// <inheritdoc cref="Equals(PartialDate)" />
    public static bool operator ==(PartialDate left, PartialDate right) => left.Equals(right);

    /// <summary>Whether any part differs.</summary>
    public static bool operator !=(PartialDate left, PartialDate right) => !left.Equals(right);

    /// <summary>
    /// Whether this is over before the other starts. Compares moments if both offsets are known, and otherwise the dates
    /// and times as written.
    /// </summary>
    internal bool EndsBefore(PartialDate other) =>
        Offset is not null && other.Offset is not null
            ? SortTicks < other.SortTicks // Only times have offsets, and a time ends when it starts.
            : LocalEndTicks < other.LocalTicks;

    // Worked out from the parts rather than a .NET date type, which couldn't hold a BCE year (#6).
    private long LocalTicks => StartOfDay(Year, Month ?? 1, Day ?? 1) + (Time?.Ticks ?? 0);

    private long LocalEndTicks => Specificity switch
    {
        DateSpecificity.Year => StartOfDay(Year + 1, 1, 1) - 1,
        DateSpecificity.Month => (Month == 12 ? StartOfDay(Year + 1, 1, 1) : StartOfDay(Year, Month!.Value + 1, 1)) - 1,
        DateSpecificity.Day => LocalTicks + TimeSpan.TicksPerDay - 1,
        _ => LocalTicks,
    };

    private long SortTicks => LocalTicks - (Offset?.Ticks ?? 0);

    private static long StartOfDay(int year, int month, int day) => DaysFromCivil(year, month, day) * TimeSpan.TicksPerDay;

    /// <summary>Counts the days since 1 March in year 0 of the Gregorian calendar.</summary>
    private static long DaysFromCivil(int year, int month, int day)
    {
        // Counting years from March puts the leap day at the end of the year.
        var y = month <= 2 ? year - 1 : year;
        var monthsSinceMarch = (month + 9) % 12;
        var leapDays = (y / 4) - (y / 100) + (y / 400);
        return (y * 365L) + leapDays + (((153 * monthsSinceMarch) + 2) / 5) + day - 1;
    }

    private DateTimeOffset ToMoment(DateTime local, TimeZoneInfo zone, bool latest)
    {
        ArgumentNullException.ThrowIfNull(zone);
        var offset = Offset ?? GetOffset(local, zone, latest);

        // Near years 1 and 9999 the local time can be outside the range .NET supports once converted to UTC.
        var utcTicks = local.Ticks - offset.Ticks;
        return utcTicks < DateTime.MinValue.Ticks ? DateTimeOffset.MinValue
            : utcTicks > DateTime.MaxValue.Ticks ? DateTimeOffset.MaxValue
            : new DateTimeOffset(local, offset);
    }

    private static TimeSpan GetOffset(DateTime local, TimeZoneInfo zone, bool latest)
    {
        if (zone.IsAmbiguousTime(local))
        {
            // The larger the offset, the earlier the moment.
            var offsets = zone.GetAmbiguousTimeOffsets(local);
            return latest ? offsets.Min() : offsets.Max();
        }

        // In a gap, the offset from before the clocks changed moves the time forward by the length of the gap.
        return zone.GetUtcOffset(zone.IsInvalidTime(local) ? local.AddDays(-1) : local);
    }
}
