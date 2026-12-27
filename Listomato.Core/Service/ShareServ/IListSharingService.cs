using Listomato.Core.Data.Lists;

namespace Listomato.Core.Service.ShareServ;

/// <summary>Turns lists into links and back. A link holds the whole list, so sharing needs no server.</summary>
public interface IListSharingService
{
    /// <summary>Creates a link to what is still to be bought from a list.</summary>
    string CreateLink(ShoppingList list);

    /// <summary>Whether a text is more than a single entry: it holds a link to a list or has several lines.</summary>
    bool IsList(string text);

    /// <summary>Reads the list behind the link in a text, or else takes every line of the text for an entry; null when there is nothing to buy in it.</summary>
    /// <exception cref="ShareLinkException">The link is damaged or was made by a newer version of the app.</exception>
    SharedList? Read(string text);
}
