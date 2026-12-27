using System.Text.Json;

using Listomato.Data;

namespace Listomato.Repository.TextRepo;

public sealed class EmbeddedTextRepository : ITextRepository
{
    public AppTexts Load(string languageCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(languageCode);

        using var stream = typeof(EmbeddedTextRepository).Assembly.GetManifestResourceStream($"languages/{languageCode}/texts.json")
            ?? throw new ArgumentException($"The app has no texts in the language '{languageCode}'.", nameof(languageCode));
        return JsonSerializer.Deserialize(stream, TextJsonContext.Default.AppTexts)
            ?? throw new InvalidOperationException($"The texts of the language '{languageCode}' are empty.");
    }
}
