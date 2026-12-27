namespace Listomato.Core.Service.ShareServ;

/// <summary>A share link cannot be read.</summary>
public sealed class ShareLinkException : Exception
{
    /// <summary>Whether an update of the app would help; otherwise the link is damaged.</summary>
    public bool IsFromNewerVersion { get; init; }

    public ShareLinkException(string message, Exception? innerException = null) : base(message, innerException)
    {
    }
}
