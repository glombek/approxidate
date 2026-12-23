using Umbraco.Cms.Core.PropertyEditors;

namespace Umbraco.Community.ApproxiDate.PropertyEditors;

/// <summary>
/// The settings of an ApproxiDate Data Type. The defaults allow everything, and apply to any setting that hasn't been saved.
/// </summary>
/// <remarks>
/// The settings are only checked when content is saved or published, so changing them doesn't affect values already stored.
/// The client's settings.ts must use the same names and defaults.
/// </remarks>
public class ApproxiDateConfiguration
{
    /// <summary>The most specific date allowed, e.g. <see cref="DateSpecificity.Day"/> to not allow times.</summary>
    [ConfigurationField("mostSpecific")]
    public DateSpecificity MostSpecific { get; set; } = DateSpecificity.Time;

    /// <summary>
    /// The least specific date allowed, e.g. <see cref="DateSpecificity.Day"/> to only allow full dates. Can't be
    /// <see cref="DateSpecificity.Time"/>, or more specific than <see cref="MostSpecific"/>.
    /// </summary>
    [ConfigurationField("leastSpecific")]
    public DateSpecificity LeastSpecific { get; set; } = DateSpecificity.Year;

    /// <summary>Whether a value can be a range.</summary>
    [ConfigurationField("allowRanges")]
    public bool AllowRanges { get; set; } = true;

    /// <summary>Whether a date can be approximate (circa). Applies to both ends of a range.</summary>
    [ConfigurationField("allowApproximate")]
    public bool AllowApproximate { get; set; } = true;

    /// <summary>Whether times have a UTC offset.</summary>
    [ConfigurationField("utcOffset")]
    public UtcOffsetMode UtcOffset { get; set; } = UtcOffsetMode.Optional;
}
