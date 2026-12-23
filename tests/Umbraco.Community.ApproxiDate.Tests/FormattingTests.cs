using System.Globalization;
using Xunit;

namespace Umbraco.Community.ApproxiDate.Tests;

public class FormattingTests
{
    // The table from the plan on issue #2.
    [Theory]
    [InlineData("2018-03", "dd/MM/yyyy", "03/2018")]
    [InlineData("2018-03", "dddd, d MMMM yyyy", "March 2018")]
    [InlineData("2015~", "yyyy-MM-dd", "c. 2015")]
    [InlineData("2020-07-25", "d MMM yyyy HH:mm", "25 Jul 2020")]
    // Gaps at the start, middle and end.
    [InlineData("2018", "dd/MM/yyyy", "2018")]
    [InlineData("2018-03", "MM/dd/yyyy", "03/2018")]
    [InlineData("2018-03", "MMMM d, yyyy", "March 2018")]
    [InlineData("2018-03", "yyyy-MM-ddTHH:mm:ssK", "2018-03")]
    [InlineData("2020-07-25", "yyyy-MM-ddTHH:mm:ssK", "2020-07-25")]
    [InlineData("2020-07-25T14:30", "yyyy-MM-ddTHH:mm:ssK", "2020-07-25T14:30:00")]
    [InlineData("2020-07-25T14:30Z", "yyyy-MM-ddTHH:mm:ssK", "2020-07-25T14:30:00+00:00")]
    [InlineData("2020-07-25T14:30-05:00", "yyyy-MM-dd HH:mm zzz", "2020-07-25 14:30 -05:00")]
    [InlineData("2020-07-25T14:30", "HH:mm zzz, d MMM", "14:30 25 Jul")]
    [InlineData("2020-07-25T14:30", "ss.FFFK", "00")]
    // Quoted and escaped text isn't a field, and only separators next to a gap go.
    [InlineData("2018-03", "d 'day of' MMMM yyyy", "March 2018")]
    [InlineData("2018-03", "'Date: 'dd/MM/yyyy' (approx)'", "Date: 03/2018 (approx)")]
    [InlineData("2018-03", @"\d\a\y d MMMM\/yyyy", "day March/2018")]
    [InlineData("2018-03", "d MMMM 'd/M:H' yyyy", "March d/M:H 2018")]
    [InlineData("2018-03", "d \"it's\" yyyy", "2018")]
    // One field left, which .NET would otherwise read as a standard format.
    [InlineData("2018-03", "d M", "3")]
    [InlineData("2018-03", "%M", "3")]
    [InlineData("2018-03", "yyyy", "2018")]
    // Nothing left.
    [InlineData("2018~", "HH:mm", "")]
    [InlineData("2018~", "%d", "")]
    [InlineData("2018", "'at' HH:mm", "")]
    public void Custom_formats_leave_out_missing_parts(string date, string format, string expected) =>
        AssertFormat(expected, date, format, "en-GB");

    [Theory]
    [InlineData("2018", "en-GB", "2018")]
    [InlineData("2018-03", "en-GB", "March 2018")]
    [InlineData("2018-03~", "en-GB", "c. March 2018")]
    [InlineData("2020-07-25", "en-GB", "25 July 2020")]
    [InlineData("2020-07-25T14:30", "en-GB", "25 July 2020 14:30")]
    [InlineData("2020-07-25T14:30+01:00", "en-GB", "25 July 2020 14:30")]
    [InlineData("2020-07-25", "en-US", "July 25, 2020")]
    [InlineData("2018-03", "fr-FR", "mars 2018")]
    [InlineData("2020-07-25", "fr-FR", "25 juillet 2020")]
    [InlineData("2020-07-25", "ja-JP", "2020年7月25日")]
    public void The_default_format_is_readable(string date, string culture, string expected)
    {
        AssertFormat(expected, date, null, culture);
        AssertFormat(expected, date, "", culture);
    }

    [Theory]
    [InlineData("0416", null, "en-GB", "416")]
    [InlineData("0850~", null, "en-GB", "c. 850")]
    [InlineData("0079-10", null, "en-GB", "October 79")]
    [InlineData("0079-08-24", null, "en-GB", "24 August 79")]
    [InlineData("0079-08-24T13:00", null, "en-GB", "24 August 79 13:00")]
    [InlineData("0005", null, "en-GB", "5")]
    [InlineData("0079-08-24", null, "en-US", "August 24, 79")]
    [InlineData("0079-08-24", null, "ja-JP", "79年8月24日")]
    [InlineData("0079", null, "th-TH", "622")]
    [InlineData("0500", null, "th-TH", "1043")]
    // The month still changes form next to a day.
    [InlineData("0966-04-14", null, "pl-PL", "14 kwietnia 966")]
    // A format from the caller works as it does in .NET.
    [InlineData("0416", "yyyy", "en-GB", "0416")]
    [InlineData("0079-08-24", "d MMMM yyyy", "en-GB", "24 August 0079")]
    [InlineData("0079-08-24", "d", "en-GB", "24/08/0079")]
    public void Only_the_default_text_leaves_out_leading_zeros_in_the_year(string date, string? format, string culture, string expected) =>
        AssertFormat(expected, date, format, culture);

    [Fact]
    public void Leading_zeros_are_left_out_next_to_placeholders()
    {
        var options = new PartialFormatOptions { Missing = MissingPartHandling.Placeholder };
        Assert.Equal("-- October 79 --:--", PartialDate.Parse("0079-10").ToString(null, CultureInfo.GetCultureInfo("en-GB"), options));
    }

    [Theory]
    [InlineData("2018", "D", "2018")]
    [InlineData("2018-03", "D", "March 2018")]
    [InlineData("2018-03", "d", "March 2018")]
    [InlineData("2018-03", "G", "March 2018")]
    [InlineData("2020-07-25", "d", "25/07/2020")]
    [InlineData("2020-07-25", "G", "25/07/2020")]
    [InlineData("2020-07-25T14:30", "G", "25/07/2020 14:30:00")]
    [InlineData("2020-07-25T14:30", "g", "25/07/2020 14:30")]
    [InlineData("2020-07-25", "y", "July 2020")]
    [InlineData("2018-03", "M", "March")]
    [InlineData("2018", "M", "")]
    [InlineData("2020-07-25", "t", "")]
    [InlineData("2020-07-25T14:30", "t", "14:30")]
    [InlineData("2020-07-25T14:30", "s", "2020-07-25T14:30:00")]
    [InlineData("2020-07-25", "s", "2020-07-25")]
    [InlineData("2018-03~", "O", "2018-03~")]
    public void Standard_formats_suit_the_specificity(string date, string format, string expected) =>
        AssertFormat(expected, date, format, "en-GB");

    [Theory]
    [InlineData("2020-07-25T14:30", "d")]
    [InlineData("2020-07-25T14:30", "D")]
    [InlineData("2020-07-25T14:30", "f")]
    [InlineData("2020-07-25T14:30", "F")]
    [InlineData("2020-07-25T14:30", "g")]
    [InlineData("2020-07-25T14:30", "G")]
    [InlineData("2020-07-25T14:30", "m")]
    [InlineData("2020-07-25T14:30", "y")]
    [InlineData("2020-07-25T14:30", "t")]
    [InlineData("2020-07-25T14:30", "T")]
    [InlineData("2020-07-25T14:30", "s")]
    public void A_complete_date_formats_the_same_as_DateTime(string date, string format)
    {
        foreach (var name in new[] { "en-GB", "en-US", "fr-FR", "de-DE", "pl-PL", "ja-JP", "th-TH" })
        {
            var culture = CultureInfo.GetCultureInfo(name);
            var expected = new DateTime(2020, 7, 25, 14, 30, 0).ToString(format, culture);
            Assert.Equal(expected, PartialDate.Parse(date).ToString(format, culture));
        }
    }

    [Theory]
    [InlineData("de-DE", "2018-03", "dd.MM.yyyy", "03.2018")]
    [InlineData("de-DE", "2018-03", "dd/MM/yyyy", "03.2018")]
    [InlineData("es-ES", "2018-03", "d 'de' MMMM 'de' yyyy", "marzo de 2018")]
    [InlineData("ja-JP", "2018-03", "yyyy年M月d日", "2018年3月")]
    [InlineData("ja-JP", "2018", "yyyy年M月d日", "2018年")]
    [InlineData("ko-KR", "2018-03", "yyyy년 M월 d일 dddd", "2018년 3월")]
    // The month name changes form next to a day, and changes back without one.
    [InlineData("pl-PL", "2018-03-05", "d MMMM yyyy", "5 marca 2018")]
    [InlineData("pl-PL", "2018-03", "d MMMM yyyy", "marzec 2018")]
    public void Follows_the_culture(string culture, string date, string format, string expected) =>
        AssertFormat(expected, date, format, culture);

    [Fact]
    public void Uses_gregorian_months_in_cultures_with_another_calendar()
    {
        foreach (var name in new[] { "ar-SA", "fa-IR" })
        {
            var text = PartialDate.FromMonth(2018, 3).ToString("yyyy-MM", CultureInfo.GetCultureInfo(name));
            Assert.Equal("2018-03", text);

            // These calendars can't represent year 1, so this would throw if they were used.
            Assert.Equal("0001", PartialDate.FromYear(1).ToString("yyyy", CultureInfo.GetCultureInfo(name)));
        }
    }

    [Theory]
    [InlineData("2018-03", "dd/MM/yyyy", "--/03/2018")]
    [InlineData("2018~", "dd/MM/yyyy", "c. --/--/2018")]
    [InlineData("2018-03", "d", "--/03/2018")]
    [InlineData("2020-07-25", "yyyy-MM-dd HH:mm", "2020-07-25 --:--")]
    [InlineData("2018-03", null, "-- March 2018 --:--")]
    public void Can_show_placeholders(string date, string? format, string expected)
    {
        var options = new PartialFormatOptions { Missing = MissingPartHandling.Placeholder };
        Assert.Equal(expected, PartialDate.Parse(date).ToString(format, CultureInfo.GetCultureInfo("en-GB"), options));
    }

    [Fact]
    public void Can_throw_when_a_part_is_missing()
    {
        var options = new PartialFormatOptions { Missing = MissingPartHandling.Throw };
        var culture = CultureInfo.GetCultureInfo("en-GB");
        var month = PartialDate.FromMonth(2018, 3);

        Assert.Throws<FormatException>(() => month.ToString("dd/MM/yyyy", culture, options));
        Assert.Throws<FormatException>(() => month.ToString("d", culture, options));
        Assert.Equal("03/2018", month.ToString("MM/yyyy", culture, options));
        Assert.Equal("25 July 2020 14:30", PartialDate.Parse("2020-07-25T14:30").ToString(null, culture, options));
    }

    [Theory]
    [InlineData("x")]
    [InlineData("R")]
    [InlineData("u")]
    [InlineData("U")]
    [InlineData("'unclosed")]
    [InlineData("yyyy\\")]
    [InlineData("yyyy%")]
    [InlineData("%%d")]
    public void Unsupported_formats_throw(string format) =>
        Assert.Throws<FormatException>(() => PartialDate.FromYear(2018).ToString(format, CultureInfo.InvariantCulture));

    [Theory]
    [InlineData("""["2018-03","2018-08"]""", "MMM yyyy", "Mar 2018 – Aug 2018")]
    [InlineData("""["2015~","2018"]""", null, "c. 2015 – 2018")]
    [InlineData("""["2015","2018~"]""", null, "2015 – c. 2018")]
    [InlineData("""["2015","2018-03"]""", "dd/MM/yyyy", "2015 – 03/2018")]
    [InlineData("""["2015"]""", null, "2015")]
    [InlineData("""["2015","2018-03-01T10:00"]""", "HH:mm", "10:00")]
    [InlineData("""["2015~","2018"]""", "O", "2015~/2018")]
    public void Ranges_format_each_end(string json, string? format, string expected)
    {
        Assert.True(ApproxiDate.TryParseJson(json, out var value));
        Assert.Equal(expected, value!.ToString(format, CultureInfo.GetCultureInfo("en-GB")));
    }

    // The patterns are set here because they differ between versions of ICU, which .NET gets them from.
    [Theory]
    [InlineData("en-GB", "d MMMM yyyy", "2015", "2018", "2015–2018")]
    [InlineData("en-GB", "d MMMM yyyy", "0850", "0900", "850–900")]
    [InlineData("en-GB", "d MMMM yyyy", "2018-03", "2018-08", "March–August 2018")]
    [InlineData("en-GB", "d MMMM yyyy", "0850-03", "0850-08", "March–August 850")]
    [InlineData("en-GB", "d MMMM yyyy", "2020-07-25", "2020-07-27", "25–27 July 2020")]
    [InlineData("en-GB", "d MMMM yyyy", "2020-07-25", "2020-08-03", "25 July – 3 August 2020")]
    [InlineData("en-GB", "dddd, d MMMM yyyy", "2020-07-25", "2020-07-27", "25–27 July 2020")]
    [InlineData("en-GB", "d MMMM yyyy", "2020-07-25T14:30", "2020-07-25T16:00", "25 July 2020 14:30–16:00")]
    [InlineData("en-GB", "d MMMM yyyy", "2020-07-25T14:30+01:00", "2020-07-25T16:00+01:00", "25 July 2020 14:30–16:00")]
    [InlineData("en-US", "dddd, MMMM d, yyyy", "2020-07-25", "2020-07-27", "July 25–27, 2020")]
    [InlineData("en-US", "dddd, MMMM d, yyyy", "2020-07-25", "2020-08-03", "July 25 – August 3, 2020")]
    [InlineData("de-DE", "dddd, d. MMMM yyyy", "2020-07-25", "2020-07-27", "25.–27. Juli 2020")]
    [InlineData("hu-HU", "yyyy. MMMM d., dddd", "2020-07-25", "2020-07-27", "2020. július 25–27.")]
    [InlineData("hu-HU", "yyyy. MMMM d., dddd", "2020-07-25", "2020-08-03", "2020. július 25. – augusztus 3.")]
    [InlineData("ja-JP", "yyyy年M月d日dddd", "2020-07-25", "2020-07-27", "2020年7月25日–27日")]
    // In full, as they share nothing or it would be unclear
    [InlineData("en-GB", "d MMMM yyyy", "2017-03", "2018-03", "March 2017 – March 2018")]
    [InlineData("en-GB", "d MMMM yyyy", "2019-07-25", "2020-07-25", "25 July 2019 – 25 July 2020")]
    [InlineData("en-GB", "d MMMM yyyy", "2018-03~", "2018-08", "c. March 2018 – August 2018")]
    [InlineData("en-GB", "d MMMM yyyy", "2018-03~", "2018-08~", "c. March 2018 – c. August 2018")]
    [InlineData("en-GB", "d MMMM yyyy", "2018", "2018-08", "2018 – August 2018")]
    [InlineData("en-GB", "d MMMM yyyy", "2020-07-25T14:30", "2020-07-26T16:00", "25 July 2020 14:30 – 26 July 2020 16:00")]
    [InlineData("en-GB", "d MMMM yyyy", "2020-07-25T14:30+02:00", "2020-07-25T14:00+01:00", "25 July 2020 14:30 – 25 July 2020 14:00")]
    public void The_default_text_of_a_range_shows_shared_parts_once(string culture, string longDatePattern, string from, string to, string expected)
    {
        var info = new CultureInfo(culture);
        info.DateTimeFormat.LongDatePattern = longDatePattern;
        info.DateTimeFormat.YearMonthPattern = "MMMM yyyy";
        info.DateTimeFormat.ShortTimePattern = "HH:mm";
        var range = new ApproxiDate(PartialDate.Parse(from), PartialDate.Parse(to));

        Assert.Equal(expected, range.ToString(null, info));
    }

    [Theory]
    [InlineData("ca-ES", "MMMM 'del' yyyy", "març del 2018", "març–agost del 2018")]
    [InlineData("es-PE", "MMMM 'de' yyyy", "marzo de 2018", "marzo–agosto de 2018")]
    public void The_default_text_uses_the_months_own_form_without_a_day(string culture, string yearMonthPattern, string expectedMonth, string expectedRange)
    {
        var info = new CultureInfo(culture);
        info.DateTimeFormat.YearMonthPattern = yearMonthPattern;
        var month = PartialDate.FromMonth(2018, 3);

        Assert.Equal(expectedMonth, month.ToString(null, info));
        Assert.Equal(expectedRange, new ApproxiDate(month, PartialDate.FromMonth(2018, 8)).ToString(null, info));
    }

    // The patterns are set here because they differ between versions of ICU, which .NET gets them from.
    [Theory]
    [InlineData("hu-HU", "yyyy. MMMM d., dddd", "2020-07-25", "2020. július 25.")]
    [InlineData("hu-HU", "yyyy. MMMM d., dddd", "2020-07-25T14:30", "2020. július 25. 14:30")]
    [InlineData("lt-LT", "yyyy 'm'. MMMM d 'd'., dddd", "2020-07-25", "2020 m. liepos 25 d.")]
    [InlineData("lt-LT", "yyyy 'm'. MMMM d 'd'., dddd", "2020-07-25T14:30", "2020 m. liepos 25 d. 14:30")]
    [InlineData("my-MM", "yyyy၊ MMMM d၊ dddd", "2020-07-25", "2020၊ ဇူလိုင် 25")] // The last comma only joins the weekday
    public void The_default_text_keeps_the_days_own_suffix_without_the_weekday(string culture, string longDatePattern, string date, string expected)
    {
        var info = new CultureInfo(culture);
        info.DateTimeFormat.LongDatePattern = longDatePattern;
        info.DateTimeFormat.ShortTimePattern = "HH:mm";

        Assert.Equal(expected, PartialDate.Parse(date).ToString(null, info));
    }

    [Fact]
    public void The_circa_format_can_be_changed()
    {
        var options = new PartialFormatOptions { ApproximateFormat = "{0} or so" };
        ApproxiDate date = PartialDate.FromYear(2015).Approximately();
        Assert.Equal("2015 or so", date.ToString(null, CultureInfo.InvariantCulture, options));
        Assert.Throws<ArgumentException>(() => new PartialFormatOptions { ApproximateFormat = "about" });
    }

    [Theory]
    [InlineData("1883", null, false)]
    [InlineData("1680-05", null, false)]
    [InlineData("1680-05", "dd/MM/yyyy", false)]
    [InlineData("1883-08-26", null, true)]
    [InlineData("0079-08-24", null, true)]
    [InlineData("1883-08-26", "D", true)]
    [InlineData("1883-08-26", "dddd", true)]
    [InlineData("1883-08-26", "MMMM yyyy", false)]
    [InlineData("1883-08-26", "MMMM 'd' yyyy", false)]
    [InlineData("1883-08-26T17:07", "HH:mm", false)]
    public void Knows_whether_the_text_shows_a_day(string date, string? format, bool expected)
    {
        PartialDateFormatter.Format(PartialDate.Parse(date), format, CultureInfo.GetCultureInfo("fr-FR"), PartialFormatOptions.Default, out var showsDay);
        Assert.Equal(expected, showsDay);
    }

    [Fact]
    public void Works_in_interpolated_strings()
    {
        var month = PartialDate.FromMonth(2018, 3);
        ApproxiDate date = month;
        Assert.Equal("03/2018 03/2018", string.Create(CultureInfo.InvariantCulture, $"{month:dd/MM/yyyy} {date:dd/MM/yyyy}"));
    }

    // approxidate.test.ts checks the TypeScript formatter against the same cases.
    [Theory]
    [MemberData(nameof(SharedCases.Formatting), MemberType = typeof(SharedCases))]
    public void Agrees_with_the_TypeScript_formatter(string json, string culture, string expected)
    {
        Assert.True(ApproxiDate.TryParseJson(json, out var value));
        // Newer versions of ICU have a narrow space before AM and PM, and in other places.
        Assert.Equal(expected, value!.ToString(null, CultureInfo.GetCultureInfo(culture)).Replace('\u202F', ' '));
    }

    private static void AssertFormat(string expected, string date, string? format, string culture) =>
        Assert.Equal(expected, PartialDate.Parse(date).ToString(format, CultureInfo.GetCultureInfo(culture)));
}
