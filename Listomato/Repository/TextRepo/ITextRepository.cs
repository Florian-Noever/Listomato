using Listomato.Data;

namespace Listomato.Repository.TextRepo;

public interface ITextRepository
{
    /// <summary>Loads the texts of a language by its two-letter code, such as "de".</summary>
    AppTexts Load(string languageCode);
}
