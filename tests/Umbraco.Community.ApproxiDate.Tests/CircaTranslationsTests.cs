using System.Globalization;
using System.Xml.Linq;
using Microsoft.Extensions.Logging.Abstractions;
using Umbraco.Cms.Core.Services;
using Umbraco.Community.ApproxiDate.Localization;
using Xunit;

namespace Umbraco.Community.ApproxiDate.Tests;

public class CircaTranslationsTests
{
    private readonly CircaTranslations _translations = new(new LocalizedTextService(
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
    public void Finds_the_closest_usable_translation(string culture, string? expected) =>
        Assert.Equal(expected, _translations.Find(CultureInfo.GetCultureInfo(culture)));

    private static Lazy<XDocument> Language(string circa) =>
        new(() => XDocument.Parse($"""<language><area alias="approxiDate"><key alias="circa">{circa}</key></area></language>"""));
}
