namespace Umbraco.Community.ApproxiDate;

public sealed partial record ApproxiDate
{
    /// <summary>
    /// Works out an age, such as how old someone born on this date is, as a range of whole years and months that covers
    /// every age they could be. On 23 December 2026, someone born in 2018 is 7 or 8, as they're still 7 if they were born
    /// after 23 December. A range covers everyone born from its first day to its last. Any time is ignored.
    /// </summary>
    /// <param name="today">The day to work out the age on.</param>
    /// <returns>The age, or <c>null</c> if the date starts after <paramref name="today"/>.</returns>
    public ApproxiAge? GetAge(DateOnly today)
    {
        var oldest = MonthsBetween(From.GetStartDate(), today);
        if (oldest < 0)
        {
            return null;
        }

        var youngest = Math.Max(MonthsBetween((To ?? From).GetEndDate(), today), 0);
        return new ApproxiAge(youngest / 12, oldest / 12, youngest, oldest, From.IsApproximate || To?.IsApproximate == true);
    }

    // As in AddMonths, a month from a day the next month doesn't have is its last day: 31 January to 28 February is a month.
    private static int MonthsBetween(DateOnly born, DateOnly today)
    {
        var months = ((today.Year - born.Year) * 12) + today.Month - born.Month;
        return today.Day < Math.Min(born.Day, DateTime.DaysInMonth(today.Year, today.Month)) ? months - 1 : months;
    }
}
