using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Xml.Linq;
using Microsoft.Extensions.Logging.Abstractions;
using Umbraco.Cms.Core.Models.Editors;
using Umbraco.Cms.Core.Models.Validation;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Services;
using Umbraco.Community.ApproxiDate.PropertyEditors;
using Xunit;

namespace Umbraco.Community.ApproxiDate.Tests;

public class ApproxiDateDataValueEditorTests
{
    private readonly ApproxiDateDataValueEditor _editor = new(
        null!,
        new TestJsonSerializer(),
        null!,
        new DataEditorAttribute(ApproxiDatePropertyEditor.EditorAlias) { ValueType = ValueTypes.Json },
        new LocalizedTextService(new Dictionary<CultureInfo, Lazy<XDocument>>(), NullLogger<LocalizedTextService>.Instance));

    [Theory]
    [InlineData("""["2015~","2018"]""", """["2015~","2018"]""")]
    [InlineData("""[ "2020-07-25T14:30:00+00:00" ]""", """["2020-07-25T14:30Z"]""")]
    [InlineData("[]", null)]
    public void Valid_values_are_stored_in_canonical_form(string json, string? expected)
    {
        // The backoffice sends an array, but a value can also arrive as text.
        foreach (var value in new object?[] { json, JsonNode.Parse(json) })
        {
            Assert.Empty(Validate(value));
            Assert.Equal(expected, _editor.FromEditor(new ContentPropertyData(value, null), null));
        }
    }

    [Theory]
    [InlineData("""["2018-13"]""", "'2018-13' isn't a valid date.")]
    [InlineData("""["2018","2015"]""", "The end of a range can't be before its start.")]
    [InlineData("""{"from":"2018"}""", "The value must be a list of dates.")]
    public void Invalid_values_are_reported_and_kept(string json, string expected)
    {
        foreach (var value in new object?[] { json, JsonNode.Parse(json) })
        {
            Assert.Equal(expected, Assert.Single(Validate(value)).ErrorMessage);
            Assert.Equal(json, _editor.FromEditor(new ContentPropertyData(value, null), null));
        }
    }

    [Fact]
    public void No_value_is_valid_unless_required()
    {
        Assert.Empty(Validate(null));
        Assert.Null(_editor.FromEditor(new ContentPropertyData(null, null), null));
        Assert.NotEmpty(Validate(null, required: true));
        Assert.NotEmpty(Validate("[]", required: true));
    }

    [Theory]
    [InlineData(DateSpecificity.Month, "2015", "'2015' must include a month.")]
    [InlineData(DateSpecificity.Month, "2015-03", null)]
    [InlineData(DateSpecificity.Day, "2015-03", "'2015-03' must include a day.")]
    [InlineData(DateSpecificity.Day, "2015-03-02", null)]
    [InlineData(DateSpecificity.Day, "2015-03-02T14:30", null)]
    public void Dates_must_be_specific_enough(DateSpecificity least, string date, string? expected) =>
        AssertBothEnds(new() { LeastSpecific = least }, date, expected);

    [Theory]
    [InlineData(DateSpecificity.Year, "2015", null)]
    [InlineData(DateSpecificity.Year, "2015-03", "'2015-03' can only have a year.")]
    [InlineData(DateSpecificity.Month, "2015-03", null)]
    [InlineData(DateSpecificity.Month, "2015-03-02", "'2015-03-02' can only have a month and year.")]
    [InlineData(DateSpecificity.Day, "2015-03-02", null)]
    [InlineData(DateSpecificity.Day, "2015-03-02T14:30Z", "'2015-03-02T14:30Z' can't have a time.")]
    public void Dates_cannot_be_too_specific(DateSpecificity most, string date, string? expected)
    {
        AssertBothEnds(new() { MostSpecific = most }, date, expected);

        // The offset rule would only repeat that times aren't allowed.
        AssertBothEnds(new() { MostSpecific = most, UtcOffset = UtcOffsetMode.Never }, date, expected);
    }

    [Theory]
    [InlineData(UtcOffsetMode.Optional, "2015-03-02T14:30", null)]
    [InlineData(UtcOffsetMode.Optional, "2015-03-02T14:30+01:00", null)]
    [InlineData(UtcOffsetMode.Required, "2015-03-02T14:30", "'2015-03-02T14:30' must have a UTC offset.")]
    [InlineData(UtcOffsetMode.Required, "2015-03-02T14:30Z", null)]
    [InlineData(UtcOffsetMode.Required, "2015-03-02", null)]
    [InlineData(UtcOffsetMode.Never, "2015-03-02T14:30", null)]
    [InlineData(UtcOffsetMode.Never, "2015-03-02T14:30+01:00", "'2015-03-02T14:30+01:00' can't have a UTC offset.")]
    public void Times_follow_the_offset_setting(UtcOffsetMode mode, string date, string? expected) =>
        AssertBothEnds(new() { UtcOffset = mode }, date, expected);

    [Fact]
    public void Approximate_dates_can_be_turned_off()
    {
        AssertBothEnds(new() { AllowApproximate = false }, "2015~", "'2015~' can't be approximate.");
        AssertBothEnds(new() { AllowApproximate = false }, "2015", null);
    }

    [Fact]
    public void Ranges_can_be_turned_off()
    {
        var settings = new ApproxiDateConfiguration { AllowRanges = false };

        Assert.Empty(Validate("""["2015"]""", settings));
        Assert.Equal("This must be a single date, not a range.", Assert.Single(Validate("""["2015","2018"]""", settings)).ErrorMessage);
    }

    [Fact]
    public void Every_problem_is_reported_once()
    {
        var settings = new ApproxiDateConfiguration { LeastSpecific = DateSpecificity.Day, AllowRanges = false, AllowApproximate = false };

        Assert.Equal(
            ["This must be a single date, not a range.", "'2015~' must include a day.", "'2015~' can't be approximate."],
            Validate("""["2015~","2015~"]""", settings).Select(result => result.ErrorMessage));
        Assert.Empty(Validate(null, settings));
        Assert.Empty(Validate("[]", settings));
    }

    [Fact]
    public void Values_the_settings_no_longer_allow_are_kept()
    {
        var value = new ContentPropertyData("""["2015~","2018"]""", new ApproxiDateConfiguration { AllowRanges = false, AllowApproximate = false });

        Assert.Equal("""["2015~","2018"]""", _editor.FromEditor(value, null));
    }

    [Fact]
    public void Unfinished_dates_are_reported_but_not_kept()
    {
        const string json = """{"unfinished":{"from":{"year":"","month":3,"approximate":false}}}""";
        foreach (var value in new object?[] { json, JsonNode.Parse(json) })
        {
            Assert.Equal("The date isn't finished, or doesn't exist.", Assert.Single(Validate(value, required: true)).ErrorMessage);
            Assert.Null(_editor.FromEditor(new ContentPropertyData(value, null), """["2018"]"""));
        }
    }

    [Fact]
    public void Agrees_with_the_backoffice_client()
    {
        // The client's date-check.test.ts checks the date editor against the same file.
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
        var cases = JsonSerializer.Deserialize<SharedCase[]>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "validation-cases.json")), options)!;

        Assert.All(cases, c => Assert.Equal(c.Valid, Validate(c.Value.ToJsonString(), c.Settings).Count == 0));
    }

    private sealed record SharedCase(JsonArray Value, ApproxiDateConfiguration Settings, bool Valid);

    /// <summary>Checks the date on its own, and at either end of a range with a date that's always allowed.</summary>
    private void AssertBothEnds(ApproxiDateConfiguration settings, string date, string? expected)
    {
        var other = settings.LeastSpecific > DateSpecificity.Year ? "{0}-01-01" : "{0}";
        string[] values = [$"[\"{date}\"]", $"[\"{date}\",\"{string.Format(other, 2020)}\"]", $"[\"{string.Format(other, 2010)}\",\"{date}\"]"];
        foreach (var value in values)
        {
            Assert.Equal(expected is null ? [] : [expected], Validate(value, settings).Select(result => result.ErrorMessage));
        }
    }

    private List<System.ComponentModel.DataAnnotations.ValidationResult> Validate(object? value, ApproxiDateConfiguration? settings = null, bool required = false)
    {
        // Umbraco sets this from the Data Type before it validates.
        _editor.ConfigurationObject = settings;
        return _editor.Validate(value, required, null, PropertyValidationContext.Empty()).ToList();
    }

    private sealed class TestJsonSerializer : IJsonSerializer
    {
        public string Serialize(object? input) => JsonSerializer.Serialize(input);

        public T? Deserialize<T>(string input) => JsonSerializer.Deserialize<T>(input);

        public bool TryDeserialize<T>(object input, [NotNullWhen(true)] out T? value)
            where T : class => throw new NotSupportedException();
    }
}
