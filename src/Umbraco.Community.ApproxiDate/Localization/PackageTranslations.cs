using System.Globalization;
using Umbraco.Cms.Core.Services;

namespace Umbraco.Community.ApproxiDate.Localization;

/// <summary>Finds this package's text in Umbraco's language files.</summary>
internal sealed class PackageTranslations(ILocalizedTextService localizedTextService)
{
    private const string Area = "approxiDate";
    private const string Token = "%0%";

    /// <summary>
    /// Gets how to write an approximate date, as a <see cref="PartialFormatOptions.ApproximateFormat"/>. Returns
    /// <c>null</c> if there's no translation, or it would lose the date.
    /// </summary>
    public string? FindCircaFormat(CultureInfo culture) =>
        Find("circa", culture, text => text.Contains(Token, StringComparison.Ordinal))
            ?.Replace(Token, PartialFormatOptions.DateToken, StringComparison.Ordinal);

    /// <summary>Gets the message for an error, or the English one if there's no translation.</summary>
    public string GetMessage(ApproxiDateError error, CultureInfo culture)
    {
        var key = error.Kind switch
        {
            ApproxiDateErrorKind.NotAList => "notAList",
            ApproxiDateErrorKind.InvalidDate => "invalidDate",
            ApproxiDateErrorKind.TooManyDates => "tooManyDates",
            ApproxiDateErrorKind.EndsBeforeStart => "endsBeforeStart",
            _ => throw new ArgumentOutOfRangeException(nameof(error)),
        };

        return Find(key, culture, _ => true)?.Replace(Token, error.Text, StringComparison.Ordinal) ?? error.ToString();
    }

    /// <summary>Looks in the culture, then its parents, e.g. fr-CA then fr.</summary>
    private string? Find(string key, CultureInfo culture, Func<string, bool> isUsable)
    {
        for (var current = culture; !current.Equals(CultureInfo.InvariantCulture); current = current.Parent)
        {
            // Language files with two-letter names are listed under a full culture, such as fr-FR for fr.xml.
            var supported = localizedTextService.ConvertToSupportedCultureWithRegionCode(current);

            // Umbraco logs a warning each time it's asked for a language it doesn't have, so check first.
            if (!localizedTextService.GetSupportedCultures().Contains(supported))
            {
                continue;
            }

            // Umbraco returns the key in brackets if there's no text for it.
            var text = localizedTextService.Localize(Area, key, supported);
            if (text != $"[{key}]" && isUsable(text))
            {
                return text;
            }
        }

        return null;
    }
}
