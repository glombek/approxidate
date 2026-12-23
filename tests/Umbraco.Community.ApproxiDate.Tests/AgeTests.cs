using Xunit;

namespace Umbraco.Community.ApproxiDate.Tests;

public class AgeTests
{
    // approxidate.test.ts checks the TypeScript helper against the same cases.
    [Theory]
    [MemberData(nameof(SharedCases.Ages), MemberType = typeof(SharedCases))]
    public void Counts_only_as_precisely_as_the_date_is_known(string json, string today, int?[]? expected)
    {
        Assert.True(ApproxiDate.TryParseJson(json, out var value));
        var age = value!.GetAge(DateOnly.Parse(today, System.Globalization.CultureInfo.InvariantCulture));

        if (expected is null)
        {
            Assert.Null(age);
            return;
        }

        Assert.Equal(new ApproxiAge(expected[0]!.Value, expected[1]!.Value, expected[2], expected[3], expected[4] == 1), age);
    }

    [Fact]
    public void Knows_whether_the_age_is_exact()
    {
        var today = new DateOnly(2026, 12, 23);
        Assert.True(new ApproxiDate(PartialDate.FromYear(2018)).GetAge(today)!.Value.IsExact);
        Assert.False(new ApproxiDate(PartialDate.FromYear(2018), PartialDate.FromYear(2019)).GetAge(today)!.Value.IsExact);
    }
}
