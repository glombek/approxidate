using System.Text.RegularExpressions;
using Umbraco.Community.ApproxiDate.PropertyEditors;
using Xunit;

namespace Umbraco.Community.ApproxiDate.Tests;

public class ApproxiDateConfigurationEditorTests
{
    private readonly ApproxiDateConfigurationEditor _editor = new(null!);

    [Fact]
    public void Missing_settings_get_the_defaults()
    {
        var settings = _editor.ToConfigurationEditor(new Dictionary<string, object> { ["mostSpecific"] = "Day" });

        Assert.Equal(
            new Dictionary<string, object>
            {
                ["mostSpecific"] = "Day",
                ["leastSpecific"] = "Year",
                ["allowRanges"] = true,
                ["allowApproximate"] = true,
                ["utcOffset"] = "Optional",
            },
            settings);
    }

    [Fact]
    public void Every_field_has_a_default_that_matches_the_configuration()
    {
        var defaults = new ApproxiDateConfiguration();
        var settings = _editor.ToConfigurationEditor(new Dictionary<string, object>());

        Assert.Equal(_editor.Fields.Select(field => field.Key).Order(), settings.Keys.Order());
        foreach (var field in _editor.Fields)
        {
            var value = typeof(ApproxiDateConfiguration).GetProperty(field.PropertyName!)!.GetValue(defaults);
            Assert.Equal(value!.ToString(), settings[field.Key].ToString());
        }
    }

    [Fact]
    public void Client_has_the_same_defaults()
    {
        var source = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "settings.ts"));
        var block = Regex.Match(source, @"APPROXIDATE_DEFAULT_SETTINGS[^=]*= \{(.*?)\};", RegexOptions.Singleline).Groups[1].Value;
        var client = Regex.Matches(block, @"(\w+): ""?(\w+)""?,").ToDictionary(match => match.Groups[1].Value, match => match.Groups[2].Value);

        var server = _editor.ToConfigurationEditor(new Dictionary<string, object>())
            .ToDictionary(setting => setting.Key, setting => setting.Value is bool value ? (value ? "true" : "false") : setting.Value.ToString()!);
        Assert.Equal(server, client);
    }

    [Theory]
    [InlineData("Year", "Time")]
    [InlineData("Day", "Time")]
    [InlineData("Day", "Day")]
    [InlineData("Year", "Year")]
    public void Valid_limits_can_be_saved(string least, string most) => Assert.Empty(Validate(("leastSpecific", least), ("mostSpecific", most)));

    [Theory]
    [InlineData("Month", "Year")]
    [InlineData("Day", "Month")]
    [InlineData("Time", "Time")]
    public void Limits_that_contradict_each_other_cannot_be_saved(string least, string most) =>
        Assert.Equal(["leastSpecific"], Assert.Single(Validate(("leastSpecific", least), ("mostSpecific", most))).MemberNames);

    [Fact]
    public void The_least_specific_setting_is_checked_against_the_default_most_specific_one()
    {
        Assert.Empty(Validate());
        Assert.Empty(Validate(("leastSpecific", "Day")));
        Assert.NotEmpty(Validate(("leastSpecific", "Time")));
    }

    [Theory]
    [InlineData("mostSpecific", "Decade")]
    [InlineData("mostSpecific", "day")]
    [InlineData("leastSpecific", 1)]
    [InlineData("utcOffset", "Sometimes")]
    [InlineData("allowRanges", "yes")]
    [InlineData("allowApproximate", 1)]
    public void Unknown_values_cannot_be_saved(string key, object value) =>
        Assert.Equal([key], Assert.Single(Validate((key, value))).MemberNames);

    private List<System.ComponentModel.DataAnnotations.ValidationResult> Validate(params (string Key, object Value)[] settings) =>
        _editor.Validate(settings.ToDictionary(setting => setting.Key, setting => setting.Value)).ToList();
}
