using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.PropertyEditors.DeliveryApi;
using Umbraco.Community.ApproxiDate.DeliveryApi;

namespace Umbraco.Community.ApproxiDate.PropertyEditors;

/// <summary>
/// Gives templates an <see cref="ApproxiDate"/>, and the Delivery API an <see cref="ApproxiDateApiValue"/>. Either is
/// <c>null</c> if there's no value, or the stored value isn't valid.
/// </summary>
public class ApproxiDateValueConverter : PropertyValueConverterBase, IDeliveryApiPropertyValueConverter
{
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
        inter is ApproxiDate value ? new ApproxiDateApiValue(value) : null;
}
