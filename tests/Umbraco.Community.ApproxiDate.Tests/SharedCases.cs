using System.Text.Json;
using Xunit;

namespace Umbraco.Community.ApproxiDate.Tests;

/// <summary>Reads the cases in <c>tests/shared</c>, which the TypeScript formatter is checked against too.</summary>
internal static class SharedCases
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static TheoryData<string, string, string> Formatting()
    {
        var data = new TheoryData<string, string, string>();
        foreach (var c in Read<FormattingCase>("formatting-cases.json"))
        {
            data.Add(JsonSerializer.Serialize(c.Value), c.Culture, c.Expected);
        }

        return data;
    }

    public static TheoryData<string, string, ApproxiAge?, string?> Ages()
    {
        var data = new TheoryData<string, string, ApproxiAge?, string?>();
        foreach (var c in Read<AgeCase>("age-cases.json"))
        {
            // The age is [minYears, maxYears, minMonths, maxMonths, approximate].
            ApproxiAge? age = c.Age is { } a
                ? new(a[0].GetInt32(), a[1].GetInt32(), a[2].GetInt32(), a[3].GetInt32(), a[4].GetBoolean())
                : null;
            data.Add(JsonSerializer.Serialize(c.Value), c.Today, age, c.Text);
        }

        return data;
    }

    private static T[] Read<T>(string file) =>
        JsonSerializer.Deserialize<T[]>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, file)), Options)!;

    private sealed record FormattingCase(string[] Value, string Culture, string Expected);

    private sealed record AgeCase(string[] Value, string Today, JsonElement[]? Age, string? Text);
}
