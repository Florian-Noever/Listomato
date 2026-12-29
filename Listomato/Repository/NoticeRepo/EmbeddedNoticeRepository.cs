namespace Listomato.Repository.NoticeRepo;

public sealed class EmbeddedNoticeRepository : INoticeRepository
{
    private const string LicenceFile = "LICENSE.txt";
    private const string NoticesFile = "THIRD-PARTY-NOTICES.md";

    public string Load() => Read(LicenceFile) + Environment.NewLine + Read(NoticesFile);

    private static string Read(string file)
    {
        using var stream = typeof(EmbeddedNoticeRepository).Assembly.GetManifestResourceStream(file) ?? throw new InvalidOperationException($"The file '{file}' is missing.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
