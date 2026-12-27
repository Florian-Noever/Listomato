namespace Listomato.Core.Service.ShareServ;

/// <summary>The address of the web version, which opens the links.</summary>
public sealed record ShareAddress(string Url)
{
    public static ShareAddress Default { get; } = new("https://florian-noever.github.io/Listomato/");
}
