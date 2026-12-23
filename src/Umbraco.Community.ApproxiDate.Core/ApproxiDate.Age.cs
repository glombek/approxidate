namespace Umbraco.Community.ApproxiDate;

public sealed partial record ApproxiDate
{
    /// <summary>
    /// Works out an age, such as how old someone born on this date is, as a range of whole years and months. A date is
    /// only counted as precisely as it's known: someone born in 2018 is 8 in 2026, all year. A range gives the ages of both
    /// ends, and any between. Any time is ignored.
    /// </summary>
    /// <param name="today">The day to work out the age on.</param>
    /// <returns>The age, or <c>null</c> if the date starts after <paramref name="today"/>.</returns>
    public ApproxiAge? GetAge(DateOnly today)
    {
        var (startYears, startMonths) = Since(From, today);
        if ((startMonths ?? startYears) < 0)
        {
            return null;
        }

        // The start isn't always the oldest: in February 2026, March 2018 is 7 years ago, but 2018 is 8.
        var (endYears, endMonths) = Since(To ?? From, today);
        var hasMonths = startMonths is not null && endMonths is not null;
        return new ApproxiAge(
            Math.Max(Math.Min(startYears, endYears), 0),
            Math.Max(startYears, endYears),
            hasMonths ? Math.Max(Math.Min(startMonths!.Value, endMonths!.Value), 0) : null,
            hasMonths ? Math.Max(startMonths!.Value, endMonths!.Value) : null,
            From.IsApproximate || To?.IsApproximate == true);
    }

    private static (int Years, int? Months) Since(PartialDate date, DateOnly today)
    {
        if (date.Month is not { } month)
        {
            // As people count.
            return (today.Year - date.Year, null);
        }

        var months = ((today.Year - date.Year) * 12) + today.Month - month;
        if (date.Day is { } day && today.Day < day)
        {
            months--;
        }

        return ((int)Math.Floor(months / 12.0), months);
    }
}
