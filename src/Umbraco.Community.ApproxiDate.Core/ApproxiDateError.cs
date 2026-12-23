namespace Umbraco.Community.ApproxiDate;

/// <summary>What's wrong with a value. The names, in camel case, are also the keys of the messages in en.xml.</summary>
internal enum ApproxiDateErrorKind
{
    NotAList,
    InvalidDate,
    TooManyDates,
    EndsBeforeStart,
    Unfinished,

    // Valid dates that a Data Type's settings don't allow
    MonthRequired,
    DayRequired,
    YearOnly,
    MonthOnly,
    TimeNotAllowed,
    RangeNotAllowed,
    ApproximateNotAllowed,
    OffsetRequired,
    OffsetNotAllowed,
}

/// <summary>Why a value isn't a valid <see cref="ApproxiDate"/>, or isn't allowed.</summary>
/// <param name="Kind">What's wrong.</param>
/// <param name="Text">The date that's wrong, if it's one date rather than the whole value.</param>
internal sealed record ApproxiDateError(ApproxiDateErrorKind Kind, string? Text = null)
{
    /// <summary>The message in English. The Umbraco package's en.xml has the same text.</summary>
    public override string ToString() => Kind switch
    {
        ApproxiDateErrorKind.NotAList => "The value must be a list of dates.",
        ApproxiDateErrorKind.InvalidDate => $"'{Text}' isn't a valid date.",
        ApproxiDateErrorKind.TooManyDates => "A range can only have a start and an end.",
        ApproxiDateErrorKind.EndsBeforeStart => "The end of a range can't be before its start.",
        ApproxiDateErrorKind.Unfinished => "The date isn't finished, or doesn't exist.",
        ApproxiDateErrorKind.MonthRequired => $"'{Text}' must include a month.",
        ApproxiDateErrorKind.DayRequired => $"'{Text}' must include a day.",
        ApproxiDateErrorKind.YearOnly => $"'{Text}' can only have a year.",
        ApproxiDateErrorKind.MonthOnly => $"'{Text}' can only have a month and year.",
        ApproxiDateErrorKind.TimeNotAllowed => $"'{Text}' can't have a time.",
        ApproxiDateErrorKind.RangeNotAllowed => "This must be a single date, not a range.",
        ApproxiDateErrorKind.ApproximateNotAllowed => $"'{Text}' can't be approximate.",
        ApproxiDateErrorKind.OffsetRequired => $"'{Text}' must have a UTC offset.",
        ApproxiDateErrorKind.OffsetNotAllowed => $"'{Text}' can't have a UTC offset.",
        _ => throw new InvalidOperationException($"There's no message for {Kind}."),
    };
}
