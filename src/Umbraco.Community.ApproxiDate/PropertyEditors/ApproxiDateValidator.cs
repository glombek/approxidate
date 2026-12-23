using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Umbraco.Cms.Core.Models.Validation;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Services;
using Umbraco.Community.ApproxiDate.Localization;

namespace Umbraco.Community.ApproxiDate.PropertyEditors;

/// <summary>
/// Checks that a value is a real date, or a range whose end isn't over before its start.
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
        if (!ApproxiDate.TryParseJson(json, out _, out ApproxiDateError? error))
        {
            // The UI culture is the language the editor uses the backoffice in.
            yield return new ValidationResult(_translations.GetMessage(error, CultureInfo.CurrentUICulture), ["value"]);
        }

        // The Data Type's limits (#3) belong here, checked against the parsed value and dataTypeConfiguration.
    }
}
