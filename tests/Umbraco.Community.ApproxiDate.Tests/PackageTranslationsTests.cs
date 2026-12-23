using System.Globalization;
using System.Text.Json;
using System.Xml.Linq;
using Microsoft.Extensions.Logging.Abstractions;
using Umbraco.Cms.Core.Services;
using Umbraco.Community.ApproxiDate.Localization;
using Xunit;

namespace Umbraco.Community.ApproxiDate.Tests;

public class PackageTranslationsTests
{
    private readonly PackageTranslations _translations = new(new LocalizedTextService(
        new Dictionary<CultureInfo, Lazy<XDocument>>
        {
            // The file the package ships. Umbraco falls back to en-US for anything a language doesn't have.
            [CultureInfo.GetCultureInfo("en-US")] = new(() => XDocument.Load(Path.Combine(AppContext.BaseDirectory, "en.xml"))),
            [CultureInfo.GetCultureInfo("fr")] = Language("vers %0%"),
            [CultureInfo.GetCultureInfo("ja-JP")] = Language("%0%頃"),
            [CultureInfo.GetCultureInfo("de-DE")] = Language("ca."),
            [CultureInfo.GetCultureInfo("it-IT")] = new(() => XDocument.Parse("<language />")),
        },
        NullLogger<LocalizedTextService>.Instance));

    [Theory]
    [InlineData("en-US", "c. {0}")]
    [InlineData("fr-CA", "vers {0}")]
    [InlineData("ja-JP", "{0}頃")]
    [InlineData("de-DE", null)] // Would lose the date
    [InlineData("it-IT", "c. {0}")] // Has a language file, but not this text
    [InlineData("es-ES", null)]
    [InlineData("", null)]
    public void Finds_the_closest_usable_circa_format(string culture, string? expected)
    {
        Assert.Equal(expected, _translations.FindCircaFormat(CultureInfo.GetCultureInfo(culture), showsDay: false));

        // None of these have their own text for a day.
        Assert.Equal(expected, _translations.FindCircaFormat(CultureInfo.GetCultureInfo(culture), showsDay: true));
    }

    [Theory]
    [InlineData("fr-FR", "vers le {0}")]
    [InlineData("fr-CA", "vers le {0}")]
    [InlineData("en-US", "on or about {0}")]
    [InlineData("ja-JP", "{0}頃")] // Its own circa, not the English circaDay
    [InlineData("de-DE", "ca. {0}")] // Its circaDay would lose the date
    public void Finds_the_circa_format_for_a_day(string culture, string expected)
    {
        var translations = new PackageTranslations(new LocalizedTextService(
            new Dictionary<CultureInfo, Lazy<XDocument>>
            {
                [CultureInfo.GetCultureInfo("en-US")] = Language("c. %0%", "on or about %0%"),
                [CultureInfo.GetCultureInfo("fr")] = Language("vers %0%", "vers le %0%"),
                [CultureInfo.GetCultureInfo("ja-JP")] = Language("%0%頃"),
                [CultureInfo.GetCultureInfo("de-DE")] = Language("ca. %0%", "ca."),
            },
            NullLogger<LocalizedTextService>.Instance));

        Assert.Equal(expected, translations.FindCircaFormat(CultureInfo.GetCultureInfo(culture), showsDay: true));
    }

    [Theory]
    [InlineData("fr-CA", "« 2018-13 » (vers 2018-13)")]
    [InlineData("it-IT", "'2018-13' isn't a valid date.")]
    [InlineData("es-ES", "'2018-13' isn't a valid date.")]
    public void Messages_are_translated_or_in_English(string culture, string expected) =>
        Assert.Equal(expected, _translations.GetMessage(new ApproxiDateError(ApproxiDateErrorKind.InvalidDate, "2018-13"), CultureInfo.GetCultureInfo(culture)));

    [Fact]
    public void The_shipped_messages_match_the_built_in_English()
    {
        // Find falls back to the built-in text if a key is missing, so check the file itself.
        var shipped = XDocument.Load(Path.Combine(AppContext.BaseDirectory, "en.xml")).Descendants("key").ToDictionary(key => key.Attribute("alias")!.Value, key => key.Value);

        foreach (var kind in Enum.GetValues<ApproxiDateErrorKind>())
        {
            Assert.Equal(new ApproxiDateError(kind, "%0%").ToString(), shipped[JsonNamingPolicy.CamelCase.ConvertName(kind.ToString())]);
            Assert.Equal(
                new ApproxiDateError(kind, "x").ToString(),
                _translations.GetMessage(new ApproxiDateError(kind, "x"), CultureInfo.GetCultureInfo("en-US")));
        }
    }

    [Theory]
    [InlineData("en-US", "ageYears", "{0} years")]
    [InlineData("en-US", "ageApproximate", "about {0}")]
    [InlineData("fr-CA", "ageYear", "{0} an")]
    [InlineData("fr-CA", "ageApproximate", "environ {0}")]
    [InlineData("it-IT", "ageYears", "{0} years")] // Has only some of the words, so none of them are used
    [InlineData("it-IT", "ageYear", "{0} year")]
    [InlineData("de-DE", "ageMonths", "{0} months")] // One of its words would lose the number
    [InlineData("es-ES", "ageYears", "{0} years")]
    public void Finds_a_whole_set_of_age_words(string culture, string key, string expected)
    {
        var translations = new PackageTranslations(new LocalizedTextService(
            new Dictionary<CultureInfo, Lazy<XDocument>>
            {
                [CultureInfo.GetCultureInfo("en-US")] = new(() => XDocument.Load(Path.Combine(AppContext.BaseDirectory, "en.xml"))),
                [CultureInfo.GetCultureInfo("fr")] = AgeWords("%0% an", "%0% ans", "%0% mois", "%0% mois", "environ %0%"),
                [CultureInfo.GetCultureInfo("it-IT")] = new(() => XDocument.Parse("""<language><area alias="approxiDate"><key alias="ageYears">%0% anni</key></area></language>""")),
                [CultureInfo.GetCultureInfo("de-DE")] = AgeWords("%0% Jahr", "Jahre", "%0% Monat", "%0% Monate", "etwa %0%"),
            },
            NullLogger<LocalizedTextService>.Instance));

        Assert.Equal(expected, translations.FindAgeFormat(CultureInfo.GetCultureInfo(culture), key));
    }

    private static Lazy<XDocument> AgeWords(string year, string years, string month, string months, string approximate) =>
        new(() => XDocument.Parse($"""<language><area alias="approxiDate"><key alias="ageYear">{year}</key><key alias="ageYears">{years}</key><key alias="ageMonth">{month}</key><key alias="ageMonths">{months}</key><key alias="ageApproximate">{approximate}</key></area></language>"""));

    [Fact]
    public void The_shipped_age_text_matches_the_built_in_English()
    {
        var shipped = XDocument.Load(Path.Combine(AppContext.BaseDirectory, "en.xml")).Descendants("key").ToDictionary(key => key.Attribute("alias")!.Value, key => key.Value);
        var options = new AgeFormatOptions
        {
            YearFormat = shipped["ageYear"].Replace("%0%", "{0}"),
            YearsFormat = shipped["ageYears"].Replace("%0%", "{0}"),
            MonthFormat = shipped["ageMonth"].Replace("%0%", "{0}"),
            MonthsFormat = shipped["ageMonths"].Replace("%0%", "{0}"),
            ApproximateFormat = shipped["ageApproximate"].Replace("%0%", "{0}"),
        };

        foreach (var age in new ApproxiAge[] { new(1, 1, 12, 23, true), new(7, 8, 95, 107, false), new(0, 0, 1, 1, false), new(0, 1, 5, 18, false) })
        {
            foreach (var monthsUnder in new[] { 0, 2 })
            {
                foreach (var culture in new[] { CultureInfo.InvariantCulture, CultureInfo.GetCultureInfo("en-GB"), CultureInfo.GetCultureInfo("ar-EG") })
                {
                    Assert.Equal(
                        age.ToString(culture, new AgeFormatOptions { MonthsUnder = monthsUnder }),
                        age.ToString(culture, options with { MonthsUnder = monthsUnder }));
                }
            }
        }
    }

    private static Lazy<XDocument> Language(string circa, string? circaDay = null) =>
        new(() => XDocument.Parse($"""<language><area alias="approxiDate"><key alias="circa">{circa}</key>{(circaDay is null ? "" : $"""<key alias="circaDay">{circaDay}</key>""")}<key alias="invalidDate">« %0% » ({circa})</key></area></language>"""));
}
