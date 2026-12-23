using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Umbraco.Cms.Core.Models.Validation;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Services;
using Umbraco.Community.ApproxiDate.Localization;

namespace Umbraco.Community.ApproxiDate.PropertyEditors;

/// <summary>
/// Checks that a value is a real date, or a range whose end isn't over before its start, and that the Data Type allows it.
/// </summary>
internal sealed class ApproxiDateValidator(IJsonSerializer jsonSerializer, ILocalizedTextService localizedTextService) : IValueValidator
{
    private readonly PackageTranslations _translations = new(localizedTextService);

    /// <inheritdoc />
    public IEnumerable<ValidationResult> Validate(
        object? value,
        string? valueType,
        object? dataTypeConfiguration,
        PropertyValidationContext validationContext)
    {
        var json = value as string ?? (value is null ? null : jsonSerializer.Serialize(value));
        if (UnfinishedDate.IsMatch(json))
        {
            return [ToResult(new(ApproxiDateErrorKind.Unfinished))];
        }

        if (!ApproxiDate.TryParseJson(json, out var date, out ApproxiDateError? error))
        {
            return [ToResult(error)];
        }

        var settings = ConfigurationEditor.ConfigurationAs<ApproxiDateConfiguration>(dataTypeConfiguration) ?? new();
        return date is null ? [] : FindDisallowed(date, settings).Distinct().Select(ToResult);
    }

    private static IEnumerable<ApproxiDateError> FindDisallowed(ApproxiDate value, ApproxiDateConfiguration settings)
    {
        if (value.IsRange && !settings.AllowRanges)
        {
            yield return new(ApproxiDateErrorKind.RangeNotAllowed);
        }

        PartialDate[] dates = value.To is { } to ? [value.From, to] : [value.From];
        foreach (var date in dates)
        {
            var text = date.ToEdtfString();
            if (date.Specificity < settings.LeastSpecific)
            {
                yield return new(settings.LeastSpecific == DateSpecificity.Month ? ApproxiDateErrorKind.MonthRequired : ApproxiDateErrorKind.DayRequired, text);
            }

            if (date.Specificity > settings.MostSpecific)
            {
                yield return new(
                    settings.MostSpecific switch
                    {
                        DateSpecificity.Year => ApproxiDateErrorKind.YearOnly,
                        DateSpecificity.Month => ApproxiDateErrorKind.MonthOnly,
                        _ => ApproxiDateErrorKind.TimeNotAllowed,
                    },
                    text);
            }
            else if (date.Specificity == DateSpecificity.Time)
            {
                // Only worth mentioning if the time itself is allowed.
                if (date.Offset is null && settings.UtcOffset == UtcOffsetMode.Required)
                {
                    yield return new(ApproxiDateErrorKind.OffsetRequired, text);
                }
                else if (date.Offset is not null && settings.UtcOffset == UtcOffsetMode.Never)
                {
                    yield return new(ApproxiDateErrorKind.OffsetNotAllowed, text);
                }
            }

            if (date.IsApproximate && !settings.AllowApproximate)
            {
                yield return new(ApproxiDateErrorKind.ApproximateNotAllowed, text);
            }
        }
    }

    // The UI culture is the language the editor uses the backoffice in.
    private ValidationResult ToResult(ApproxiDateError error) =>
        new(_translations.GetMessage(error, CultureInfo.CurrentUICulture), ["value"]);
}
