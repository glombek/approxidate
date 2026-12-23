using System.Globalization;
using Umbraco.Cms.Core.Services;

namespace Umbraco.Community.ApproxiDate.Localization;

/// <summary>Finds how to write an approximate date in Umbraco's language files.</summary>
internal sealed class CircaTranslations(ILocalizedTextService localizedTextService)
{
    private const string Area = "approxiDate";
    private const string Key = "circa";
    private const string DateToken = "%0%";

    /// <summary>
    /// Gets the format for a culture, or the closest parent that has one, e.g. fr-CA then fr. Returns <c>null</c> if
    /// there's no usable translation.
    /// </summary>
    public string? Find(CultureInfo culture)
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

            // A missing key comes back as "[circa]". That has no token, and neither does a translation that would lose the date.
            var text = localizedTextService.Localize(Area, Key, supported);
            if (text.Contains(DateToken, StringComparison.Ordinal))
            {
                return text.Replace(DateToken, PartialFormatOptions.DateToken, StringComparison.Ordinal);
            }
        }

        return null;
    }
}
