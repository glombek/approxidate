using System.Globalization;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.PropertyEditors.DeliveryApi;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Community.ApproxiDate.DeliveryApi;

namespace Umbraco.Community.ApproxiDate.PropertyEditors;

/// <summary>
/// Gives templates an <see cref="ApproxiDate"/>, and the Delivery API an <see cref="ApproxiDateApiValue"/>. Either is
/// <c>null</c> if there's no value, or the stored value isn't valid.
/// </summary>
public class ApproxiDateValueConverter : PropertyValueConverterBase, IDeliveryApiPropertyValueConverter
{
    private readonly IVariationContextAccessor _variationContextAccessor;
    private readonly IDefaultCultureAccessor _defaultCultureAccessor;

    /// <summary>Creates the converter.</summary>
    public ApproxiDateValueConverter(IVariationContextAccessor variationContextAccessor, IDefaultCultureAccessor defaultCultureAccessor)
    {
        _variationContextAccessor = variationContextAccessor;
        _defaultCultureAccessor = defaultCultureAccessor;
    }

    /// <inheritdoc />
    public override bool IsConverter(IPublishedPropertyType propertyType) =>
        propertyType.EditorAlias == ApproxiDatePropertyEditor.EditorAlias;

    /// <inheritdoc />
    public override Type GetPropertyValueType(IPublishedPropertyType propertyType) => typeof(ApproxiDate);

    /// <inheritdoc />
    public override PropertyCacheLevel GetPropertyCacheLevel(IPublishedPropertyType propertyType) => PropertyCacheLevel.Element;

    /// <inheritdoc />
    public override bool? IsValue(object? value, PropertyValueLevel level) => level switch
    {
        // Text is only a value if it can be read as a date, which isn't known until it's converted.
        PropertyValueLevel.Source => value is string source && !string.IsNullOrWhiteSpace(source) ? null : false,
        _ => value is ApproxiDate,
    };

    /// <inheritdoc />
    public override object? ConvertSourceToIntermediate(IPublishedElement owner, IPublishedPropertyType propertyType, object? source, bool preview) =>
        ApproxiDate.TryParseJson(source as string, out var value) ? value : null;

    /// <inheritdoc />
    public PropertyCacheLevel GetDeliveryApiPropertyCacheLevel(IPublishedPropertyType propertyType) => PropertyCacheLevel.Element;

    /// <inheritdoc />
    public Type GetDeliveryApiPropertyValueType(IPublishedPropertyType propertyType) => typeof(ApproxiDateApiValue);

    /// <inheritdoc />
    public object? ConvertIntermediateToDeliveryApiObject(IPublishedElement owner, IPublishedPropertyType propertyType, PropertyCacheLevel referenceCacheLevel, object? inter, bool preview, bool expanding) =>
        inter is ApproxiDate value ? new ApproxiDateApiValue(value, GetRequestedCulture) : null;

    // The Delivery API puts the Accept-Language header, or the domain's language, in the variation context. It doesn't set
    // the thread's culture.
    private CultureInfo GetRequestedCulture() =>
        FindCulture(_variationContextAccessor.VariationContext?.Culture)
        ?? FindCulture(_defaultCultureAccessor.DefaultCulture)
        ?? CultureInfo.CurrentCulture;

    internal static CultureInfo? FindCulture(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        try
        {
            // The header can hold anything, so ignore names that aren't real cultures.
            var culture = CultureInfo.GetCultureInfo(name, predefinedOnly: true);

            // GetCultureInfo leaves out the date settings of the Windows user the site runs as, but templates use them if
            // the page is in that user's language. This includes them, so that both give the same text.
            return new CultureInfo(culture.Name);
        }
        catch (CultureNotFoundException)
        {
            return null;
        }
    }
}
