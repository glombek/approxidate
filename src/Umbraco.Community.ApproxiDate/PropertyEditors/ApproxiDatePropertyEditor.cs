using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.PropertyEditors;

namespace Umbraco.Community.ApproxiDate.PropertyEditors;

/// <summary>
/// The server side of the ApproxiDate property editor. Stores its value as JSON.
/// </summary>
[DataEditor(EditorAlias, ValueType = ValueTypes.Json, ValueEditorIsReusable = true)]
public class ApproxiDatePropertyEditor : DataEditor
{
    /// <summary>
    /// The schema alias. The client's constants.ts must use the same value.
    /// </summary>
    public const string EditorAlias = "Umbraco.Community.ApproxiDate";

    private readonly IIOHelper _ioHelper;

    /// <summary>Creates the property editor.</summary>
    public ApproxiDatePropertyEditor(IDataValueEditorFactory dataValueEditorFactory, IIOHelper ioHelper)
        : base(dataValueEditorFactory) => _ioHelper = ioHelper;

    /// <inheritdoc />
    protected override IDataValueEditor CreateValueEditor() =>
        DataValueEditorFactory.Create<ApproxiDateDataValueEditor>(Attribute!);

    /// <inheritdoc />
    protected override IConfigurationEditor CreateConfigurationEditor() => new ApproxiDateConfigurationEditor(_ioHelper);
}
