using Avalonia.Controls;

namespace Listomato.Service.TopLevelServ;

public sealed class TopLevelProvider : ITopLevelProvider
{
    private TopLevel? _topLevel;

    public void SetTopLevel(TopLevel topLevel) => _topLevel = topLevel;

    public TopLevel GetTopLevel() => _topLevel ?? throw new InvalidOperationException("The main view is not shown yet.");
}
