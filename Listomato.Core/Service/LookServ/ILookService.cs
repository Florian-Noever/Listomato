using Listomato.Core.Data.Catalog;

namespace Listomato.Core.Service.LookServ;

/// <summary>Decides on the symbol and the department of an entry.</summary>
public interface ILookService
{
    /// <summary>What the user has chosen for the entry, or else what the recognized article has.</summary>
    ItemLook GetLook(string name);

    /// <summary>What the recognized article has, whatever the user has chosen.</summary>
    ItemLook GetRecognizedLook(string name);
}
