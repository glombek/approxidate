using System.ComponentModel.DataAnnotations;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.PropertyEditors;

namespace Umbraco.Community.ApproxiDate.PropertyEditors;

/// <summary>Reads the Data Type's settings, and stops invalid ones being saved.</summary>
internal sealed class ApproxiDateConfigurationEditor(IIOHelper ioHelper) : ConfigurationEditor<ApproxiDateConfiguration>(ioHelper)
{
    /// <summary>
    /// Adds the defaults for settings that haven't been saved, so the backoffice always gets all of them.
    /// </summary>
    public override IDictionary<string, object> ToConfigurationEditor(IDictionary<string, object> configuration)
    {
        var defaults = new ApproxiDateConfiguration();
        var settings = new Dictionary<string, object>
        {
            ["mostSpecific"] = defaults.MostSpecific.ToString(),
            ["leastSpecific"] = defaults.LeastSpecific.ToString(),
            ["allowRanges"] = defaults.AllowRanges,
            ["allowApproximate"] = defaults.AllowApproximate,
            ["utcOffset"] = defaults.UtcOffset.ToString(),
        };

        foreach (var (key, value) in configuration)
        {
            settings[key] = value;
        }

        return settings;
    }

    /// <summary>Checks the settings. Umbraco logs the messages, but doesn't show them in the backoffice.</summary>
    public override IEnumerable<ValidationResult> Validate(IDictionary<string, object> configuration)
    {
        var settings = ToConfigurationEditor(configuration);
        var errors = new List<ValidationResult>();

        var mostSpecific = ReadEnum<DateSpecificity>("mostSpecific");
        var leastSpecific = ReadEnum<DateSpecificity>("leastSpecific");
        ReadEnum<UtcOffsetMode>("utcOffset");
        CheckBool("allowRanges");
        CheckBool("allowApproximate");

        if (leastSpecific == DateSpecificity.Time)
        {
            errors.Add(new ValidationResult("leastSpecific can't be Time.", ["leastSpecific"]));
        }
        else if (leastSpecific > mostSpecific)
        {
            errors.Add(new ValidationResult($"leastSpecific ({leastSpecific}) can't be more specific than mostSpecific ({mostSpecific}).", ["leastSpecific"]));
        }

        return errors;

        // Umbraco would also read numbers and other casing, but the backoffice only recognises the exact names.
        T? ReadEnum<T>(string key)
            where T : struct, Enum
        {
            var name = settings[key]?.ToString();
            if (Enum.GetNames<T>().Contains(name))
            {
                return Enum.Parse<T>(name!);
            }

            errors.Add(new ValidationResult($"{key} must be one of: {string.Join(", ", Enum.GetNames<T>())}.", [key]));
            return null;
        }

        void CheckBool(string key)
        {
            if (settings[key] is not bool)
            {
                errors.Add(new ValidationResult($"{key} must be true or false.", [key]));
            }
        }
    }
}
