using Listomato.Service.NotificationServ;

using Material3.Avalonia.Controls;

namespace Listomato.Tests;

internal sealed class RecordingNotificationService : INotificationService
{
    public List<(string Message, string? ActionText, Action? Action)> Messages { get; } = [];

    public void Setup(SnackbarHost host)
    {
    }

    public void Show(string message) => Messages.Add((message, null, null));

    public void Show(string message, string actionText, Action action) => Messages.Add((message, actionText, action));
}
