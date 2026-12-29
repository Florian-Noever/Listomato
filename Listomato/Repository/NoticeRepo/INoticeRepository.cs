namespace Listomato.Repository.NoticeRepo;

public interface INoticeRepository
{
    /// <summary>Loads the licence of the app and those of everything it is made of.</summary>
    string Load();
}
