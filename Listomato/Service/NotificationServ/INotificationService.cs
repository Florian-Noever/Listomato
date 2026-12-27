using Material3.Avalonia.Controls;

namespace Listomato.Service.NotificationServ;

/// <summary>Shows short messages above the input bar.</summary>
public interface INotificationService
{
    void Setup(SnackbarHost host);

    void Show(string message);

    /// <summary>Shows a message with a button, which stays a little longer.</summary>
    void Show(string message, string actionText, Action action);
}
