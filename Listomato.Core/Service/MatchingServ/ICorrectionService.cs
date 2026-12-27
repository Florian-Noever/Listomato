namespace Listomato.Core.Service.MatchingServ;

public interface ICorrectionService
{
    /// <summary>Writes an entry without its typing mistake: "Tomtaen" becomes "Tomaten". Null when there is none, or when it is not clear what is meant.</summary>
    string? Correct(string name);
}
