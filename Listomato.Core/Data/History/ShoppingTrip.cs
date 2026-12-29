namespace Listomato.Core.Data.History;

/// <summary>What was ticked off in one go, with times as the clock on the wall showed them.</summary>
public sealed record ShoppingTrip
{
    public required DateTimeOffset Start { get; init; }

    /// <summary>When the last item was ticked off.</summary>
    public required DateTimeOffset End { get; init; }

    /// <summary>The ids of the articles, which stay the same when the language changes.</summary>
    public IReadOnlyList<string> Articles { get; init; } = [];

    /// <summary>The names of what the catalogue does not know.</summary>
    public IReadOnlyList<string> Others { get; init; } = [];
}
