using System.Globalization;
using Xunit;

namespace Umbraco.Community.ApproxiDate.Tests;

public class PartialDateTests
{
    private static readonly TimeZoneInfo London = TimeZoneInfo.FindSystemTimeZoneById("Europe/London");
    private static readonly TimeZoneInfo Tokyo = TimeZoneInfo.FindSystemTimeZoneById("Asia/Tokyo");
    private static readonly TimeZoneInfo NewYork = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");

    [Theory]
    [InlineData("2015", DateSpecificity.Year)]
    [InlineData("0001", DateSpecificity.Year)]
    [InlineData("9999", DateSpecificity.Year)]
    [InlineData("2015~", DateSpecificity.Year)]
    [InlineData("2018-03", DateSpecificity.Month)]
    [InlineData("2018-03~", DateSpecificity.Month)]
    [InlineData("2020-02-29", DateSpecificity.Day)]
    [InlineData("1912-04-15T02:20", DateSpecificity.Time)]
    [InlineData("1912-04-15T00:00", DateSpecificity.Time)]
    [InlineData("1969-07-20T20:17:40Z", DateSpecificity.Time)]
    [InlineData("2020-07-25T14:30:00.5+01:00", DateSpecificity.Time)]
    [InlineData("2020-07-25T14:30:00.0000001-14:00~", DateSpecificity.Time)]
    [InlineData("2020-07-25T14:30+05:45", DateSpecificity.Time)]
    public void Canonical_text_round_trips(string text, DateSpecificity specificity)
    {
        var date = PartialDate.Parse(text);

        Assert.Equal(text, date.ToEdtfString());
        Assert.Equal(specificity, date.Specificity);
        Assert.Equal(text.EndsWith('~'), date.IsApproximate);
    }

    [Theory]
    [InlineData("2020-07-25T14:30:00", "2020-07-25T14:30")]
    [InlineData("2020-07-25T14:30:05.500", "2020-07-25T14:30:05.5")]
    [InlineData("2020-07-25T14:30+00:00", "2020-07-25T14:30Z")]
    public void Equivalent_text_becomes_canonical(string text, string canonical) =>
        Assert.Equal(canonical, PartialDate.Parse(text).ToEdtfString());

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("~")]
    [InlineData("~2018")]
    [InlineData("2018~~")]
    [InlineData("2018?")]
    [InlineData(" 2018")]
    [InlineData("2018 ")]
    [InlineData("218")]
    [InlineData("20180")]
    [InlineData("0000")]
    [InlineData("-0043")]
    [InlineData("+2018")]
    [InlineData("٢٠١٨")]
    [InlineData("2018-")]
    [InlineData("2018-3")]
    [InlineData("2018-00")]
    [InlineData("2018-13")]
    [InlineData("2018-03-")]
    [InlineData("2018-03-00")]
    [InlineData("2018-04-31")]
    [InlineData("2019-02-29")]
    [InlineData("1900-02-29")]
    [InlineData("2018-03T14:30")]
    [InlineData("2018-03-01T")]
    [InlineData("2018-03-01T14")]
    [InlineData("2018-03-01 14:30")]
    [InlineData("2018-03-01T24:00")]
    [InlineData("2018-03-01T14:60")]
    [InlineData("2018-03-01T14:30:60")]
    [InlineData("2018-03-01T14:30:00.")]
    [InlineData("2018-03-01T14:30:00.12345678")]
    [InlineData("2018-03-01T14:30z")]
    [InlineData("2018-03-01T14:30+1:00")]
    [InlineData("2018-03-01T14:30+0100")]
    [InlineData("2018-03-01T14:30+01:60")]
    [InlineData("2018-03-01T14:30+14:01")]
    [InlineData("2018-03-01T14:30-00:00")]
    [InlineData("2018-03-01T14:30Z+01:00")]
    [InlineData("2018-03-01Z")]
    [InlineData("0001-01-01T00:00+01:00")]
    [InlineData("9999-12-31T23:30-01:00")]
    public void Invalid_text_is_rejected(string? text)
    {
        Assert.False(PartialDate.TryParse(text, out var result));
        Assert.Equal(default, result);
        if (text is not null)
        {
            Assert.Throws<FormatException>(() => PartialDate.Parse(text));
        }
    }

    [Fact]
    public void Parsing_keeps_an_unknown_offset_unknown()
    {
        Assert.Null(PartialDate.Parse("1912-04-15T02:20").Offset);
        Assert.Equal(TimeSpan.Zero, PartialDate.Parse("1912-04-15T02:20Z").Offset);
    }

    [Fact]
    public void Factories_and_conversions_keep_only_what_is_known()
    {
        Assert.Equal("2015", PartialDate.FromYear(2015).ToEdtfString());
        Assert.Equal("2018-03~", PartialDate.FromMonth(2018, 3).Approximately().ToEdtfString());
        Assert.Equal("2020-07-25", PartialDate.FromDay(2020, 7, 25).ToEdtfString());

        PartialDate day = new DateOnly(2020, 7, 25);
        PartialDate moment = new DateTimeOffset(2020, 7, 25, 14, 30, 0, TimeSpan.FromHours(1));
        Assert.Equal("2020-07-25", day.ToEdtfString());
        Assert.Equal("2020-07-25T14:30+01:00", moment.ToEdtfString());

        var utc = new DateTime(2020, 7, 25, 14, 30, 0, DateTimeKind.Utc);
        Assert.Equal("2020-07-25T14:30", PartialDate.FromDateTime(utc).ToEdtfString());
    }

    [Fact]
    public void Factories_reject_dates_that_do_not_exist()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PartialDate.FromYear(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => PartialDate.FromYear(10000));
        Assert.Throws<ArgumentOutOfRangeException>(() => PartialDate.FromMonth(2018, 13));
        Assert.Throws<ArgumentOutOfRangeException>(() => PartialDate.FromDay(2019, 2, 29));
    }

    [Fact]
    public void Default_is_a_usable_value()
    {
        PartialDate date = default;

        Assert.Equal("0001", date.ToEdtfString());
        Assert.Equal(PartialDate.FromYear(1), date);
        Assert.Equal(DateOnly.MinValue, date.GetStartDate());
    }

    [Theory]
    [InlineData("2015", "2015-01-01", "2015-12-31")]
    [InlineData("2015~", "2015-01-01", "2015-12-31")]
    [InlineData("2018-03", "2018-03-01", "2018-03-31")]
    [InlineData("2023-02", "2023-02-01", "2023-02-28")]
    [InlineData("2024-02", "2024-02-01", "2024-02-29")]
    [InlineData("1900-02", "1900-02-01", "1900-02-28")]
    [InlineData("2020-07-25", "2020-07-25", "2020-07-25")]
    [InlineData("2020-07-25T00:30+01:00", "2020-07-25", "2020-07-25")]
    [InlineData("9999", "9999-01-01", "9999-12-31")]
    public void Start_and_end_dates_cover_the_whole_period(string text, string start, string end)
    {
        var date = PartialDate.Parse(text);

        Assert.Equal(DateOnly.Parse(start, CultureInfo.InvariantCulture), date.GetStartDate());
        Assert.Equal(DateOnly.Parse(end, CultureInfo.InvariantCulture), date.GetEndDate());
        Assert.True(date.Contains(date.GetStartDate()));
        Assert.True(date.Contains(date.GetEndDate()));
    }

    [Fact]
    public void Start_and_end_use_the_offset_in_force_at_each()
    {
        var march = PartialDate.FromMonth(2018, 3);

        AssertMoment("2018-03-01T00:00:00.0000000+00:00", march.GetStart(London));
        AssertMoment("2018-03-31T23:59:59.9999999+01:00", march.GetEnd(London));
    }

    [Fact]
    public void A_known_offset_wins_over_the_zone()
    {
        var date = PartialDate.Parse("2020-07-25T14:30-05:00");

        AssertMoment("2020-07-25T14:30:00.0000000-05:00", date.GetStart(London));
        AssertMoment("2020-07-25T14:30:00.0000000-05:00", date.GetEnd(London));
    }

    [Fact]
    public void A_time_that_happens_twice_covers_both()
    {
        var date = PartialDate.Parse("2020-10-25T01:30");

        AssertMoment("2020-10-25T01:30:00.0000000+01:00", date.GetStart(London));
        AssertMoment("2020-10-25T01:30:00.0000000+00:00", date.GetEnd(London));
    }

    [Fact]
    public void A_skipped_time_moves_forward_by_the_gap()
    {
        // 01:30 didn't exist: the clocks went from 01:00 to 02:00, so it's the moment the new clocks call 02:30.
        var date = PartialDate.Parse("2020-03-29T01:30");
        var expected = new DateTimeOffset(2020, 3, 29, 2, 30, 0, TimeSpan.FromHours(1));

        Assert.Equal(expected, date.GetStart(London));
        Assert.Equal(expected, date.GetEnd(London));
    }

    [Fact]
    public void Moments_outside_the_supported_range_are_limited_to_it()
    {
        Assert.Equal(DateTimeOffset.MinValue, PartialDate.FromYear(1).GetStart(Tokyo));
        Assert.Equal(DateTimeOffset.MaxValue, PartialDate.FromYear(9999).GetEnd(NewYork));
        Assert.Equal(DateTimeOffset.MinValue, PartialDate.FromYear(1).GetStart(TimeZoneInfo.Utc));
        Assert.Equal(DateTimeOffset.MaxValue, PartialDate.FromYear(9999).GetEnd(TimeZoneInfo.Utc));
    }

    [Theory]
    [InlineData("2018", false, false)]
    [InlineData("2018-03", false, false)]
    [InlineData("2020-07-25", true, false)]
    [InlineData("2020-07-25T14:30", true, false)]
    [InlineData("2020-07-25T14:30Z", true, true)]
    public void Exact_conversions_only_succeed_when_nothing_is_missing(string text, bool date, bool moment)
    {
        Assert.Equal(date, PartialDate.Parse(text).TryGetDateOnly(out _));
        Assert.Equal(moment, PartialDate.Parse(text).TryGetDateTimeOffset(out _));
    }

    [Fact]
    public void Sorts_by_start_then_specificity_then_offset_then_circa()
    {
        // Every pair is compared both ways, so this also checks that the order is total and agrees with Equals.
        string[] sorted =
        [
            "0001", "1999-12-31", "2020-01-01T00:30+01:00",
            "2020", "2020~", "2020-01", "2020-01~", "2020-01-01",
            "2020-01-01T00:00", "2020-01-01T00:00~", "2020-01-01T00:00Z", "2020-01-01T01:00+01:00",
            "2020-01-01T00:00:00.0000001", "2020-02-29", "2020-03", "2020-12-31", "2021", "9999-12-31T23:59",
        ];

        for (var i = 0; i < sorted.Length; i++)
        {
            for (var j = 0; j < sorted.Length; j++)
            {
                var (a, b) = (PartialDate.Parse(sorted[i]), PartialDate.Parse(sorted[j]));
                Assert.True(Math.Sign(a.CompareTo(b)) == Math.Sign(i.CompareTo(j)), $"{a.ToEdtfString()} and {b.ToEdtfString()}");
                Assert.Equal(i == j, a == b);
                Assert.True(i != j || a.GetHashCode() == b.GetHashCode());
            }
        }
    }

    [Fact]
    public void Sorts_every_day_in_calendar_order()
    {
        // The sort uses its own day count, so check it across leap years and centuries.
        var previous = PartialDate.FromDay(1895, 12, 31);
        for (var day = new DateOnly(1896, 1, 1); day.Year < 2005; day = day.AddDays(1))
        {
            PartialDate current = day;
            Assert.True(previous.CompareTo(current) < 0, day.ToString("O", CultureInfo.InvariantCulture));
            previous = current;
        }

        // One day apart means exactly 24 hours: these two are the same moment, so only the offset separates them.
        foreach (var year in new[] { 4, 100, 400, 1900, 2000, 2023, 2024 })
        {
            var lastOfFebruary = new DateOnly(year, 2, DateTime.DaysInMonth(year, 2));
            var late = PartialDate.Parse($"{lastOfFebruary:yyyy-MM-dd}T23:00-01:00");
            var early = PartialDate.Parse($"{year:0000}-03-01T00:00Z");
            var justBefore = PartialDate.Parse($"{lastOfFebruary:yyyy-MM-dd}T23:59:59.9999999Z");
            Assert.True(late.CompareTo(early) < 0);
            Assert.True(late.CompareTo(justBefore) > 0);
        }
    }

    private static void AssertMoment(string expected, DateTimeOffset actual) =>
        Assert.Equal(expected, actual.ToString("O", CultureInfo.InvariantCulture));
}
