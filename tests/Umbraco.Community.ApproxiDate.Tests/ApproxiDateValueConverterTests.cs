using System.Text.Encodings.Web;
using System.Text.Json;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Community.ApproxiDate.DeliveryApi;
using Umbraco.Community.ApproxiDate.PropertyEditors;
using Xunit;

namespace Umbraco.Community.ApproxiDate.Tests;

public class ApproxiDateValueConverterTests
{
    private static readonly JsonSerializerOptions _json = new(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private readonly TestVariationContextAccessor _variation = new() { VariationContext = new VariationContext("en-GB") };
    private readonly TestDefaultCultureAccessor _default = new();
    private readonly ApproxiDateValueConverter _converter;

    public ApproxiDateValueConverterTests() => _converter = new ApproxiDateValueConverter(_variation, _default);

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
    [InlineData("""["2015~","2018"]""", """{"from":{"value":"2015","specificity":"year","approximate":true,"formatted":"c. 2015"},"to":{"value":"2018","specificity":"year","approximate":false,"formatted":"2018"},"start":"2015-01-01","end":"2018-12-31","formatted":"c. 2015 – 2018"}""")]
    [InlineData("""["1912-04-15T02:20"]""", """{"from":{"value":"1912-04-15T02:20","specificity":"time","approximate":false,"formatted":"15 April 1912 02:20"},"to":null,"start":"1912-04-15","end":"1912-04-15","formatted":"15 April 1912 02:20"}""")]
    [InlineData("""["1680-05"]""", """{"from":{"value":"1680-05","specificity":"month","approximate":false,"formatted":"May 1680"},"to":null,"start":"1680-05-01","end":"1680-05-31","formatted":"May 1680"}""")]
    // A range across the date line, where the local dates go backwards. Two-digit days, as Windows settings can pad others.
    [InlineData("""["2020-01-16T00:30+14:00","2020-01-15T12:00-10:00"]""", """{"from":{"value":"2020-01-16T00:30+14:00","specificity":"time","approximate":false,"formatted":"16 January 2020 00:30"},"to":{"value":"2020-01-15T12:00-10:00","specificity":"time","approximate":false,"formatted":"15 January 2020 12:00"},"start":"2020-01-15","end":"2020-01-16","formatted":"16 January 2020 00:30 – 15 January 2020 12:00"}""")]
    public void Delivery_api_returns_an_object(string source, string expected)
    {
        var value = _converter.ConvertIntermediateToDeliveryApiObject(null!, null!, PropertyCacheLevel.Element, Convert(source), false, false);

        Assert.IsType<ApproxiDateApiValue>(value);
        Assert.Equal(expected, JsonSerializer.Serialize(value, _json));
    }

    [Fact]
    public void Delivery_api_text_follows_the_requested_language_even_if_the_object_is_cached()
    {
        var value = Assert.IsType<ApproxiDateApiValue>(
            _converter.ConvertIntermediateToDeliveryApiObject(null!, null!, PropertyCacheLevel.Element, Convert("""["2018-03","2018-08"]"""), false, false));

        Assert.Equal("March 2018 – August 2018", value.Formatted);

        _variation.VariationContext = new VariationContext("fr-FR");
        Assert.Equal("mars 2018 – août 2018", value.Formatted);
        Assert.Equal("mars 2018", value.From.Formatted);
        Assert.Equal("août 2018", value.To!.Formatted);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-culture")]
    public void Delivery_api_text_falls_back_to_the_default_language(string? requested)
    {
        _variation.VariationContext = requested is null ? null : new VariationContext(requested);
        _default.DefaultCulture = "de-DE";
        var value = Assert.IsType<ApproxiDateApiValue>(
            _converter.ConvertIntermediateToDeliveryApiObject(null!, null!, PropertyCacheLevel.Element, Convert("""["2018-03"]"""), false, false));

        Assert.Equal("März 2018", value.Formatted);
    }

    [Fact]
    public void Delivery_api_text_follows_the_Windows_users_date_settings_as_templates_do()
    {
        // Other systems don't have these settings, so this only checks that .NET is asked for them.
        Assert.True(ApproxiDateValueConverter.FindCulture("en-GB")!.UseUserOverride);
        Assert.Null(ApproxiDateValueConverter.FindCulture("not-a-culture"));
    }

    private object? Convert(object? source) => _converter.ConvertSourceToIntermediate(null!, null!, source, false);

    private sealed class TestVariationContextAccessor : IVariationContextAccessor
    {
        public VariationContext? VariationContext { get; set; }
    }

    private sealed class TestDefaultCultureAccessor : IDefaultCultureAccessor
    {
        public string DefaultCulture { get; set; } = "en-US";
    }
}
