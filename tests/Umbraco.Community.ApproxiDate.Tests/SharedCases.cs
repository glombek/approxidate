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

    public static TheoryData<string, string, int?[]?> Ages()
    {
        var data = new TheoryData<string, string, int?[]?>();
        foreach (var c in Read<AgeCase>("age-cases.json"))
        {
            // The last item says whether it's approximate, as 0 or 1 here.
            data.Add(JsonSerializer.Serialize(c.Value), c.Today, c.Age?.Select(item => item.ValueKind switch
            {
                JsonValueKind.Null => (int?)null,
                JsonValueKind.True => 1,
                JsonValueKind.False => 0,
                _ => item.GetInt32(),
            }).ToArray());
        }

        return data;
    }

    private static T[] Read<T>(string file) =>
        JsonSerializer.Deserialize<T[]>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, file)), Options)!;

    private sealed record FormattingCase(string[] Value, string Culture, string Expected);

    private sealed record AgeCase(string[] Value, string Today, JsonElement[]? Age);
}
