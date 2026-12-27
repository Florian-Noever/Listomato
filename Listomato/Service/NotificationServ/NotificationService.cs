using Material3.Avalonia.Controls;

namespace Listomato.Service.NotificationServ;

public sealed class NotificationService : INotificationService
{
    private static readonly TimeSpan _actionTime = TimeSpan.FromSeconds(7);

    private SnackbarHost? _host;

    public void Setup(SnackbarHost host) => _host = host;

    public void Show(string message) => _host?.Show(message);

    public void Show(string message, string actionText, Action action) => _host?.Show(message, actionText, _actionTime, action);
}
