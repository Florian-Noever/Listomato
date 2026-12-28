using Listomato.Desktop.Service.LifetimeServ;

namespace Listomato.Tests.Desktop;

/// <summary>Counts the requests to close the app instead of closing the test run.</summary>
internal sealed class RecordingLifetimeService : IAppLifetimeService
{
    public int Shutdowns { get; private set; }

    public void Shutdown() => Shutdowns++;
}
