using System.Globalization;
using System.Text.Json;
using Umbraco.Cms.Core.Services;

namespace Umbraco.Community.ApproxiDate.Localization;

/// <summary>Finds this package's text in Umbraco's language files.</summary>
internal sealed class PackageTranslations(ILocalizedTextService localizedTextService)
{
    private const string Area = "approxiDate";
    private const string Token = "%0%";

    private static readonly CultureInfo _fallback = CultureInfo.GetCultureInfo("en-US");

    /// <summary>
    /// Gets how to write an approximate date, as a <see cref="PartialFormatOptions.ApproximateFormat"/>. Returns
    /// <c>null</c> if there's no translation, or it would lose the date.
    /// </summary>
    /// <param name="culture">The culture.</param>
    /// <param name="showsDay">
    /// Whether the text shows a day, which some languages word differently: "vers mai 1680", but "vers le 26 mai 1680".
    /// </param>
    public string? FindCircaFormat(CultureInfo culture, bool showsDay)
    {
        foreach (var language in FindLanguages(culture))
        {
            var text = (showsDay ? FindCircaDay(language) : null) ?? FindText("circa", language);
            if (text is not null && text.Contains(Token, StringComparison.Ordinal))
            {
                return text.Replace(Token, PartialFormatOptions.DateToken, StringComparison.Ordinal);
            }
        }

        return null;
    }

    /// <summary>
    /// Gets the text for part of an age, as an <see cref="AgeFormatOptions"/> format, such as <c>{0} years</c> for
    /// <c>ageYears</c>. A language is only used if it has all the age words, so the text is never half translated. Returns
    /// <c>null</c> if neither the language nor Umbraco's English has them all.
    /// </summary>
    public string? FindAgeFormat(CultureInfo culture, string key) =>
        (FindLanguages(culture).Select(FindAgeWords).FirstOrDefault(words => words is not null)
            ?? FindLanguages(_fallback).Select(FindAgeWords).FirstOrDefault(words => words is not null))
        ?.GetValueOrDefault(key);

    private Dictionary<string, string>? FindAgeWords(CultureInfo language)
    {
        var words = new Dictionary<string, string>();
        foreach (var key in AgeFormatOptions.Keys)
        {
            var text = FindText(key, language);

            // Umbraco uses US English for anything a language doesn't have.
            var isFromEnglish = language.Name != _fallback.Name && text == FindText(key, _fallback);
            if (text is null || isFromEnglish || !text.Contains(Token, StringComparison.Ordinal))
            {
                return null;
            }

            words[key] = text.Replace(Token, PartialFormatOptions.DateToken, StringComparison.Ordinal);
        }

        return words;
    }

    private string? FindCircaDay(CultureInfo language)
    {
        var text = FindText("circaDay", language);

        // Umbraco uses US English for anything a language doesn't have. The language's own circa is better than that.
        var isFromEnglish = language.Name != _fallback.Name && text == FindText("circaDay", _fallback);
        return isFromEnglish || text?.Contains(Token, StringComparison.Ordinal) != true ? null : text;
    }

    /// <summary>
    /// Gets the message for an error, or the English one if there's no translation. The key is the error kind's name, e.g.
    /// <c>invalidDate</c>.
    /// </summary>
    public string GetMessage(ApproxiDateError error, CultureInfo culture)
    {
        var key = JsonNamingPolicy.CamelCase.ConvertName(error.Kind.ToString());
        var text = FindLanguages(culture).Select(language => FindText(key, language)).FirstOrDefault(text => text is not null);
        return text?.Replace(Token, error.Text, StringComparison.Ordinal) ?? error.ToString();
    }

    /// <summary>Finds the languages Umbraco has for the culture, then its parents, e.g. fr-CA then fr.</summary>
    private IEnumerable<CultureInfo> FindLanguages(CultureInfo culture)
    {
        for (var current = culture; !current.Equals(CultureInfo.InvariantCulture); current = current.Parent)
        {
            // Language files with two-letter names are listed under a full culture, such as fr-FR for fr.xml.
            var supported = localizedTextService.ConvertToSupportedCultureWithRegionCode(current);

            // Umbraco logs a warning each time it's asked for a language it doesn't have, so check first.
            if (localizedTextService.GetSupportedCultures().Contains(supported))
            {
                yield return supported;
            }
        }
    }

    private string? FindText(string key, CultureInfo language)
    {
        // Umbraco returns the key in brackets if there's no text for it.
        var text = localizedTextService.Localize(Area, key, language);
        return text == $"[{key}]" ? null : text;
    }
}
