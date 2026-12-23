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

    private static Lazy<XDocument> Language(string circa, string? circaDay = null) =>
        new(() => XDocument.Parse($"""<language><area alias="approxiDate"><key alias="circa">{circa}</key>{(circaDay is null ? "" : $"""<key alias="circaDay">{circaDay}</key>""")}<key alias="invalidDate">« %0% » ({circa})</key></area></language>"""));
}
