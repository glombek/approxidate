namespace Umbraco.Community.ApproxiDate;

internal enum ApproxiDateErrorKind
{
    NotAList,
    InvalidDate,
    TooManyDates,
    EndsBeforeStart,
}

/// <summary>Why stored JSON isn't a valid <see cref="ApproxiDate"/>.</summary>
/// <param name="Kind">What's wrong.</param>
/// <param name="Text">The date that isn't valid, for <see cref="ApproxiDateErrorKind.InvalidDate"/>.</param>
internal sealed record ApproxiDateError(ApproxiDateErrorKind Kind, string? Text = null)
{
    /// <summary>The message in English. The Umbraco package's en.xml has the same text.</summary>
    public override string ToString() => Kind switch
    {
        ApproxiDateErrorKind.NotAList => "The value must be a list of dates.",
        ApproxiDateErrorKind.InvalidDate => $"'{Text}' isn't a valid date.",
        ApproxiDateErrorKind.TooManyDates => "A range can only have a start and an end.",
        _ => "The end of a range can't be before its start.",
    };
}
