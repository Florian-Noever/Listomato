namespace Listomato.Repository.NoticeRepo;

public interface INoticeRepository
{
    /// <summary>Loads the licences of everything the app is made of.</summary>
    string Load();
}
