using System.ComponentModel.DataAnnotations;
using Umbraco.Cms.Core.Models.Validation;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Serialization;

namespace Umbraco.Community.ApproxiDate.PropertyEditors;

/// <summary>
/// Checks that a value is a real date, or a range whose end isn't over before its start.
/// </summary>
internal sealed class ApproxiDateValidator(IJsonSerializer jsonSerializer) : IValueValidator
{
    /// <inheritdoc />
    public IEnumerable<ValidationResult> Validate(
        object? value,
        string? valueType,
        object? dataTypeConfiguration,
        PropertyValidationContext validationContext)
    {
        var json = value as string ?? (value is null ? null : jsonSerializer.Serialize(value));
        if (!ApproxiDate.TryParseJson(json, out _, out var error))
        {
            yield return new ValidationResult(error, ["value"]);
        }

        // The Data Type's limits (#3) belong here, checked against the parsed value and dataTypeConfiguration.
    }
}
