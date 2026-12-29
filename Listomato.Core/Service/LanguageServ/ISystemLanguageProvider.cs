namespace Listomato.Core.Service.LanguageServ;

/// <summary>Tells the languages the user has set on the device.</summary>
public interface ISystemLanguageProvider
{
    /// <summary>The tags of the languages, such as "de-AT", the preferred one first.</summary>
    IReadOnlyList<string> Tags { get; }
}
