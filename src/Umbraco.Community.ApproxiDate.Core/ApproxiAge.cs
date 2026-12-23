namespace Umbraco.Community.ApproxiDate;

/// <summary>
/// An age worked out from an <see cref="ApproxiDate"/>, as a range of whole years (and months, if they're known), as the
/// date may be partial or a range.
/// </summary>
/// <param name="MinYears">The fewest whole years it can be.</param>
/// <param name="MaxYears">The most whole years it can be. The same as <paramref name="MinYears"/> if the age is known.</param>
/// <param name="MinMonths">The fewest whole months it can be, or <c>null</c> if the month isn't known.</param>
/// <param name="MaxMonths">The most whole months it can be, or <c>null</c> if the month isn't known.</param>
/// <param name="IsApproximate">Whether either date is approximate (circa).</param>
public readonly record struct ApproxiAge(int MinYears, int MaxYears, int? MinMonths, int? MaxMonths, bool IsApproximate)
{
    /// <summary>Whether the age is known to the year, rather than being a range.</summary>
    public bool IsExact => MinYears == MaxYears;
}
