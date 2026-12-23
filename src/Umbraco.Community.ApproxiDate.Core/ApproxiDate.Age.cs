namespace Umbraco.Community.ApproxiDate;

public sealed partial record ApproxiDate
{
    /// <summary>
    /// Works out an age, such as how old someone born on this date is, as a range of whole years and months. A date is
    /// only counted as precisely as it's known: someone born in 2018 is 8 in 2026, all year. A range gives the ages from its
    /// end to its start. Any time is ignored.
    /// </summary>
    /// <param name="today">The day to work out the age on.</param>
    /// <returns>The age, or <c>null</c> if the date starts after <paramref name="today"/>.</returns>
    public ApproxiAge? GetAge(DateOnly today)
    {
        var (oldestYears, oldestMonths) = Since(From, today);
        var (youngestYears, youngestMonths) = Since(To ?? From, today);
        if ((oldestMonths ?? oldestYears) < 0)
        {
            return null;
        }

        var hasMonths = oldestMonths is not null && youngestMonths is not null;
        return new ApproxiAge(
            Math.Max(youngestYears, 0),
            oldestYears,
            hasMonths ? Math.Max(youngestMonths!.Value, 0) : null,
            hasMonths ? oldestMonths : null,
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
