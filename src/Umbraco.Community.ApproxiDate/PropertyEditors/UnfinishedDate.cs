using System.Text.Json;

namespace Umbraco.Community.ApproxiDate.PropertyEditors;

/// <summary>
/// Recognises what the date editor sends while a date is unfinished, such as a day with no month. It can't be published,
/// and isn't kept in a draft.
/// </summary>
/// <remarks>
/// The client needs a value for it, as Umbraco throws away an editor and its own checks when someone switches tab. Without
/// one, the page could be published with no date. The client's date-check.ts writes it.
/// </remarks>
internal static class UnfinishedDate
{
    public static bool IsMatch(string? json)
    {
        if (json?.TrimStart().StartsWith('{') != true)
        {
            return false;
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            return document.RootElement.TryGetProperty("unfinished", out _);
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
