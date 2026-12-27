using Avalonia.Controls;

namespace Listomato.Service.TopLevelServ;

/// <summary>Gives services access to the window, or to what stands for it on phones and in the browser.</summary>
public interface ITopLevelProvider
{
    void SetTopLevel(TopLevel topLevel);

    /// <exception cref="InvalidOperationException">The main view is not shown yet.</exception>
    TopLevel GetTopLevel();
}
