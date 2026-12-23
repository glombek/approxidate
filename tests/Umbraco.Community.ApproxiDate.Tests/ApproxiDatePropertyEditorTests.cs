using System.Reflection;
using System.Text.RegularExpressions;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Community.ApproxiDate.PropertyEditors;
using Xunit;

namespace Umbraco.Community.ApproxiDate.Tests;

public class ApproxiDatePropertyEditorTests
{
    [Fact]
    public void Is_registered_as_a_json_data_editor()
    {
        var attribute = typeof(ApproxiDatePropertyEditor).GetCustomAttribute<DataEditorAttribute>();

        Assert.NotNull(attribute);
        Assert.Equal("Umbraco.Community.ApproxiDate", attribute.Alias);
        Assert.Equal(ValueTypes.Json, attribute.ValueType);
    }

    [Fact]
    public void Client_uses_the_same_schema_alias()
    {
        // If these drift apart, the backoffice shows the editor but the server can't save its Data Type.
        var constants = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "constants.ts"));
        var match = Regex.Match(constants, "APPROXIDATE_SCHEMA_ALIAS = \"([^\"]+)\"");

        Assert.True(match.Success);
        Assert.Equal(ApproxiDatePropertyEditor.EditorAlias, match.Groups[1].Value);
    }
}
