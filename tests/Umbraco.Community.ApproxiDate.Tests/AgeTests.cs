using System.Globalization;
using Xunit;

namespace Umbraco.Community.ApproxiDate.Tests;

public class AgeTests
{
    private static readonly CultureInfo British = CultureInfo.GetCultureInfo("en-GB");

    // approxidate.test.ts checks the TypeScript helper against the same cases.
    [Theory]
    [MemberData(nameof(SharedCases.Ages), MemberType = typeof(SharedCases))]
    public void Covers_every_age_the_date_allows(string json, string today, ApproxiAge? expected, string? text)
    {
        Assert.True(ApproxiDate.TryParseJson(json, out var value));
        var age = value!.GetAge(DateOnly.Parse(today, CultureInfo.InvariantCulture));

        Assert.Equal(expected, age);
        Assert.Equal(text, age?.ToString(British));
    }

    [Fact]
    public void Knows_whether_the_age_is_exact()
    {
        var today = new DateOnly(2026, 12, 23);
        Assert.False(new ApproxiDate(PartialDate.FromYear(2018)).GetAge(today)!.Value.IsExact);
        Assert.True(new ApproxiDate(PartialDate.FromDay(2018, 3, 5)).GetAge(today)!.Value.IsExact);
    }

    [Theory]
    [InlineData(1, 1, 12, 23, false, 0, "1 year")]
    [InlineData(1, 1, 12, 12, false, 2, "12 months")]
    [InlineData(0, 0, 1, 1, false, 2, "1 month")]
    [InlineData(0, 1, 1, 13, true, 2, "about 1–13 months")]
    [InlineData(0, 1, 1, 13, true, 1, "about 0–1 years")]
    [InlineData(40, 41, 480, 495, false, 2, "40–41 years")]
    public void Can_be_written_as_text(int minYears, int maxYears, int minMonths, int maxMonths, bool approximate, int monthsUnder, string expected)
    {
        var age = new ApproxiAge(minYears, maxYears, minMonths, maxMonths, approximate);
        Assert.Equal(expected, age.ToString(British, new AgeFormatOptions { MonthsUnder = monthsUnder }));
    }

    [Fact]
    public void The_words_can_be_changed()
    {
        var options = new AgeFormatOptions { YearsFormat = "{0} ans", YearFormat = "{0} an", ApproximateFormat = "environ {0}" };
        var french = CultureInfo.GetCultureInfo("fr-FR");
        Assert.Equal("environ 7–8 ans", new ApproxiAge(7, 8, 95, 107, true).ToString(french, options));
        Assert.Equal("1 an", new ApproxiAge(1, 1, 30, 30, false).ToString(french, options with { MonthsUnder = 0 }));
        Assert.Throws<ArgumentException>(() => new AgeFormatOptions { YearsFormat = "years" });
    }

    [Fact]
    public void The_words_are_in_the_current_culture_for_other_providers()
    {
        var culture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            AgeFormatOptions.FindFormat = (language, key) => language.Name == "fr-FR" && key == "ageYears" ? "{0} ans" : null;
            Assert.Equal("7–8 ans", new ApproxiAge(7, 8, 95, 107, false).ToString(NumberFormatInfo.InvariantInfo));
            Assert.Equal("7–8 years", new ApproxiAge(7, 8, 95, 107, false).ToString(British));
        }
        finally
        {
            AgeFormatOptions.FindFormat = null;
            CultureInfo.CurrentCulture = culture;
        }
    }

    [Fact]
    public void Works_in_interpolated_strings()
    {
        var age = new ApproxiAge(7, 8, 95, 107, false);
        Assert.Equal("Age: 7–8 years", string.Create(British, $"Age: {age}"));
        Assert.Throws<FormatException>(() => string.Create(British, $"{age:x}"));
    }
}
