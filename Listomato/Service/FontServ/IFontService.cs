namespace Listomato.Service.FontServ;

/// <summary>Takes care of fonts for the scripts the font of the app does not have.</summary>
public interface IFontService
{
    /// <summary>Raised after a font was added, as texts that were shown without it have to be laid out anew.</summary>
    event Action? Changed;

    /// <summary>Makes sure that the texts of a language can be shown, by its code such as "ja".</summary>
    Task PrepareAsync(string languageCode);
}
