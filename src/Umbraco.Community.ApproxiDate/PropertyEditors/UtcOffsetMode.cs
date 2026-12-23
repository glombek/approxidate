namespace Umbraco.Community.ApproxiDate.PropertyEditors;

/// <summary>Whether times have a UTC offset. Dates without a time never have one.</summary>
public enum UtcOffsetMode
{
    /// <summary>A time can have an offset, or leave it unknown.</summary>
    Optional,

    /// <summary>Every time needs an offset.</summary>
    Required,

    /// <summary>Times are local, with no offset.</summary>
    Never,
}
