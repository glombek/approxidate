using Xunit;

namespace Umbraco.Community.ApproxiDate.Tests;

public class ApproxiDateTests
{
    [Theory]
    [InlineData("""["2015~"]""", "2015~")]
    [InlineData("""["2015~","2018"]""", "2015~/2018")]
    [InlineData("""["2015","2018~"]""", "2015/2018~")]
    [InlineData("""["2018-03","2018-03"]""", "2018-03/2018-03")]
    [InlineData("""["1912-04-15T02:20"]""", "1912-04-15T02:20")]
    [InlineData("""["2020-07-25T14:30+01:00","2020-07-25T14:30Z"]""", "2020-07-25T14:30+01:00/2020-07-25T14:30Z")]
    public void Json_round_trips(string json, string edtf)
    {
        Assert.True(ApproxiDate.TryParseJson(json, out var value, out string? error));
        Assert.Null(error);
        Assert.Equal(json, value!.ToJson());
        Assert.Equal(edtf, value.ToEdtfString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("null")]
    [InlineData("[]")]
    public void Empty_json_is_valid_and_means_no_value(string? json)
    {
        Assert.True(ApproxiDate.TryParseJson(json, out var value));
        Assert.Null(value);
    }

    [Theory]
    [InlineData("2018", "The value must be a list of dates.")]
    [InlineData("nonsense", "The value must be a list of dates.")]
    [InlineData("[", "The value must be a list of dates.")]
    [InlineData("\"2018\"", "The value must be a list of dates.")]
    [InlineData("[2018]", "The value must be a list of dates.")]
    [InlineData("""{"from":"2018"}""", "The value must be a list of dates.")]
    [InlineData("""["2018-13"]""", "'2018-13' isn't a valid date.")]
    [InlineData("""["2018",null]""", "'' isn't a valid date.")]
    [InlineData("""["2018",""]""", "'' isn't a valid date.")]
    [InlineData("""["2016","2017","2018"]""", "A range can only have a start and an end.")]
    [InlineData("""["2018","2015"]""", "The end of a range can't be before its start.")]
    [InlineData("""["2018-03","2018-02"]""", "The end of a range can't be before its start.")]
    [InlineData("""["2019-01","2018-12"]""", "The end of a range can't be before its start.")]
    [InlineData("""["2018-03-02","2018-03-01"]""", "The end of a range can't be before its start.")]
    [InlineData("""["2018-03-02T00:00","2018-03-01"]""", "The end of a range can't be before its start.")]
    [InlineData("""["2020-07-25T14:30Z","2020-07-25T14:30+01:00"]""", "The end of a range can't be before its start.")]
    public void Invalid_json_is_rejected_with_a_reason(string json, string expected)
    {
        Assert.False(ApproxiDate.TryParseJson(json, out var value, out string? error));
        Assert.Null(value);
        Assert.Equal(expected, error);
    }

    [Theory]
    [InlineData("2018", "2018-03")]
    [InlineData("2018-03", "2018")]
    [InlineData("2018-12-31T23:59", "2018")]
    [InlineData("2018-12-31", "2018-12")]
    [InlineData("2020-02-29", "2020-02")]
    [InlineData("2018-03-01T23:59", "2018-03-01")]
    [InlineData("9999-12-31", "9999")]
    [InlineData("2020-07-25", "2020-07-25T00:30+01:00")]
    [InlineData("2020-07-25T14:30", "2020-07-25T14:30+01:00")]
    public void A_range_can_mix_specificities_and_offsets(string from, string to) =>
        Assert.True(new ApproxiDate(PartialDate.Parse(from), PartialDate.Parse(to)).IsRange);

    [Fact]
    public void A_backwards_range_cannot_be_created() =>
        Assert.Throws<ArgumentException>(() => new ApproxiDate(PartialDate.FromYear(2018), PartialDate.FromYear(2015)));

    [Fact]
    public void Start_and_end_span_the_range()
    {
        var range = new ApproxiDate(PartialDate.FromMonth(2018, 3), PartialDate.FromMonth(2018, 8));
        Assert.Equal(new DateOnly(2018, 3, 1), range.GetStartDate());
        Assert.Equal(new DateOnly(2018, 8, 31), range.GetEndDate());
        Assert.Equal(new DateTimeOffset(2018, 3, 1, 0, 0, 0, TimeSpan.Zero), range.GetStart(TimeZoneInfo.Utc));
        Assert.Equal(new DateTimeOffset(2018, 9, 1, 0, 0, 0, TimeSpan.Zero).AddTicks(-1), range.GetEnd(TimeZoneInfo.Utc));

        ApproxiDate single = PartialDate.FromYear(2018);
        Assert.False(single.IsRange);
        Assert.Equal(new DateOnly(2018, 12, 31), single.GetEndDate());
    }

    [Theory]
    [InlineData("2018", "2018-12-31", true)]
    [InlineData("2018-08-31", "2018-09", false)]
    [InlineData("2018-08-31T10:00", "2018-08-31T20:00", true)]
    public void Overlaps_compares_whole_days(string a, string b, bool expected)
    {
        ApproxiDate first = PartialDate.Parse(a);
        ApproxiDate second = PartialDate.Parse(b);
        Assert.Equal(expected, first.Overlaps(second));
        Assert.Equal(expected, second.Overlaps(first));
    }

    [Fact]
    public void A_range_across_the_date_line_contains_both_local_dates()
    {
        // It starts at 21:00 UTC on 25 July and ends at 03:00 UTC on 26 July, but the local dates go backwards.
        var range = new ApproxiDate(PartialDate.Parse("2020-07-26T09:00+12:00"), PartialDate.Parse("2020-07-25T20:00-07:00"));

        Assert.False(range.Contains(new DateOnly(2020, 7, 24)));
        Assert.True(range.Contains(new DateOnly(2020, 7, 25)));
        Assert.True(range.Contains(new DateOnly(2020, 7, 26)));
        Assert.False(range.Contains(new DateOnly(2020, 7, 27)));
        Assert.True(range.Overlaps(range));
        Assert.True(range.Overlaps(PartialDate.FromDay(2020, 7, 25)));
        Assert.False(range.Overlaps(PartialDate.FromDay(2020, 7, 27)));
    }

    [Fact]
    public void Can_be_ordered_with_missing_values_first()
    {
        ApproxiDate? none = null;
        ApproxiDate year = PartialDate.FromYear(2018);
        var shortRange = new ApproxiDate(PartialDate.FromYear(2018), PartialDate.FromYear(2019));
        var longRange = new ApproxiDate(PartialDate.FromYear(2018), PartialDate.FromYear(2020));

        Assert.Equal([none, year, shortRange, longRange], new[] { longRange, year, none, shortRange }.Order());
    }

    [Fact]
    public void Equality_compares_the_dates()
    {
        Assert.Equal(new ApproxiDate(PartialDate.FromYear(2018)), PartialDate.FromYear(2018));
        Assert.NotEqual(new ApproxiDate(PartialDate.FromYear(2018)), PartialDate.FromYear(2018).Approximately());
    }
}
