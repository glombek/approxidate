using System.Text.Json;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Community.ApproxiDate.DeliveryApi;
using Umbraco.Community.ApproxiDate.PropertyEditors;
using Xunit;

namespace Umbraco.Community.ApproxiDate.Tests;

public class ApproxiDateValueConverterTests
{
    private readonly ApproxiDateValueConverter _converter = new();

    [Fact]
    public void Converts_stored_json_to_the_model()
    {
        var value = Assert.IsType<ApproxiDate>(Convert("""["2015~","2018"]"""));

        Assert.Equal(new ApproxiDate(PartialDate.FromYear(2015).Approximately(), PartialDate.FromYear(2018)), value);
        Assert.True(_converter.IsValue(value, PropertyValueLevel.Inter));
        Assert.Equal(typeof(ApproxiDate), _converter.GetPropertyValueType(null!));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("[]")]
    [InlineData("nonsense")]
    [InlineData("""["2018-13"]""")]
    [InlineData("""["2018","2015"]""")]
    [InlineData("""{"from":"2018"}""")]
    [InlineData(2018)]
    public void Missing_and_invalid_values_convert_to_null(object? source)
    {
        var value = Convert(source);

        Assert.Null(value);
        Assert.Null(_converter.ConvertIntermediateToDeliveryApiObject(null!, null!, PropertyCacheLevel.Element, value, false, false));

        // Umbraco asks about the source first, then the converted value if that didn't settle it.
        Assert.False(_converter.IsValue(source, PropertyValueLevel.Source) ?? _converter.IsValue(value, PropertyValueLevel.Inter));
    }

    [Theory]
    [InlineData("""["2015~","2018"]""", """{"from":{"value":"2015","approximate":true},"to":{"value":"2018","approximate":false}}""")]
    [InlineData("""["1912-04-15T02:20"]""", """{"from":{"value":"1912-04-15T02:20","approximate":false},"to":null}""")]
    public void Delivery_api_returns_an_object(string source, string expected)
    {
        var value = _converter.ConvertIntermediateToDeliveryApiObject(null!, null!, PropertyCacheLevel.Element, Convert(source), false, false);

        Assert.IsType<ApproxiDateApiValue>(value);
        Assert.Equal(expected, JsonSerializer.Serialize(value, JsonSerializerOptions.Web));
    }

    private object? Convert(object? source) => _converter.ConvertSourceToIntermediate(null!, null!, source, false);
}
