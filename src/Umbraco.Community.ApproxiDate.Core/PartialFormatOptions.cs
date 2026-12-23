namespace Umbraco.Community.ApproxiDate;

/// <summary>What to do when a format asks for a part of the date that isn't known.</summary>
public enum MissingPartHandling
{
    /// <summary>Leave it out, with the separator next to it: <c>dd/MM/yyyy</c> gives <c>03/2018</c>.</summary>
    Strip,

    /// <summary>Show <c>--</c> in its place: <c>dd/MM/yyyy</c> gives <c>--/03/2018</c>.</summary>
    Placeholder,

    /// <summary>Throw a <see cref="FormatException"/>.</summary>
    Throw,
}

/// <summary>Options for formatting a <see cref="PartialDate"/> or an <see cref="ApproxiDate"/>.</summary>
public sealed record PartialFormatOptions
{
    /// <summary>The options used when none are given.</summary>
    public static PartialFormatOptions Default { get; } = new();

    /// <summary>What to do with parts that aren't known.</summary>
    public MissingPartHandling Missing { get; init; } = MissingPartHandling.Strip;

    /// <summary>The text added before an approximate date.</summary>
    public string ApproximatePrefix { get; init; } = "c. ";
}
