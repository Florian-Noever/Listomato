namespace Listomato.Core.Data;

/// <summary>A document the app stores for the user.</summary>
public interface IStoredDocument
{
    /// <summary>The version of its format, so that an older app does not overwrite what it cannot read.</summary>
    int SchemaVersion { get; }
}
