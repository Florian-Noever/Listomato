namespace Listomato.Data.Icons;

/// <summary>One shape of a product icon, as tools/icons writes it. The shapes are drawn on top of each other.</summary>
public sealed record IconLayer
{
    public required string Path { get; init; }

    /// <summary>The colour of the shape, unless it has a <see cref="Gradient"/> or only a <see cref="Stroke"/>.</summary>
    public string? Fill { get; init; }

    public IconGradient? Gradient { get; init; }
    public IconStroke? Stroke { get; init; }
    public double Opacity { get; init; } = 1;

    /// <summary>The path outside of which nothing of the shape is drawn.</summary>
    public string? Clip { get; init; }

    public bool IsEvenOdd { get; init; }
}
