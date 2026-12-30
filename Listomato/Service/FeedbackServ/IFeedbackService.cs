namespace Listomato.Service.FeedbackServ;

public interface IFeedbackService
{
    /// <summary>Opens the form for feedback in the system's browser. What it says about the app is filled in and can be changed there.</summary>
    /// <exception cref="InvalidOperationException">No browser opened the form.</exception>
    Task OpenFormAsync();
}
