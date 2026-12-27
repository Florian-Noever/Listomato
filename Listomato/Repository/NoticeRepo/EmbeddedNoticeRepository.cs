namespace Listomato.Repository.NoticeRepo;

public sealed class EmbeddedNoticeRepository : INoticeRepository
{
    private const string FileName = "THIRD-PARTY-NOTICES.md";

    public string Load()
    {
        using var stream = typeof(EmbeddedNoticeRepository).Assembly.GetManifestResourceStream(FileName) ?? throw new InvalidOperationException($"The file '{FileName}' is missing.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
