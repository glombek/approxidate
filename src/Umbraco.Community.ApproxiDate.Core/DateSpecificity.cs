namespace Umbraco.Community.ApproxiDate;

/// <summary>
/// How precise a date is, from least to most specific, so values can be compared with &lt; and &gt;.
/// </summary>
public enum DateSpecificity
{
    /// <summary>Only the year is known.</summary>
    Year,

    /// <summary>The year and month are known.</summary>
    Month,

    /// <summary>The full date is known.</summary>
    Day,

    /// <summary>The full date and the time are known.</summary>
    Time,
}
