using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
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

    private List<System.ComponentModel.DataAnnotations.ValidationResult> Validate(object? value, bool required = false) =>
        _editor.Validate(value, required, null, PropertyValidationContext.Empty()).ToList();

    private sealed class TestJsonSerializer : IJsonSerializer
    {
        public string Serialize(object? input) => JsonSerializer.Serialize(input);

        public T? Deserialize<T>(string input) => JsonSerializer.Deserialize<T>(input);

        public bool TryDeserialize<T>(object input, [NotNullWhen(true)] out T? value)
            where T : class => throw new NotSupportedException();
    }
}
