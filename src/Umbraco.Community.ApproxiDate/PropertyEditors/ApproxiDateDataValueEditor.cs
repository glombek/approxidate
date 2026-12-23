using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Models.Editors;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Strings;

namespace Umbraco.Community.ApproxiDate.PropertyEditors;

/// <summary>
/// Validates values from the backoffice, and stores valid ones in their canonical form.
/// </summary>
internal sealed class ApproxiDateDataValueEditor : DataValueEditor
{
    public ApproxiDateDataValueEditor(
        IShortStringHelper shortStringHelper,
        IJsonSerializer jsonSerializer,
        IIOHelper ioHelper,
        DataEditorAttribute attribute,
        ILocalizedTextService localizedTextService)
        : base(shortStringHelper, jsonSerializer, ioHelper, attribute) =>
        Validators.Add(new ApproxiDateValidator(jsonSerializer, localizedTextService));

    /// <inheritdoc />
    public override object? FromEditor(ContentPropertyData editorValue, object? currentValue)
    {
        var json = base.FromEditor(editorValue, currentValue) as string;

        if (UnfinishedDate.IsMatch(json))
        {
            return null;
        }

        // An invalid value is kept as it is. Dropping it would lose what the editor typed and let the page be published
        // without it, where keeping it means validation still reports it. The date editor only sends
        // these for real dates that break a rule.
        return ApproxiDate.TryParseJson(json, out var value) ? value?.ToJson() : json;
    }
}
