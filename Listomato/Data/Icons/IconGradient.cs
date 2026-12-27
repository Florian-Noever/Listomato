namespace Listomato.Data.Icons;

/// <summary>A linear gradient from <see cref="Start"/> to <see cref="End"/>, or a radial one around <see cref="Center"/>.</summary>
public sealed record IconGradient
{
    public double[]? Start { get; init; }
    public double[]? End { get; init; }

    public double[]? Center { get; init; }
    public double[]? Focus { get; init; }
    public double Radius { get; init; }

    public required IReadOnlyList<IconGradientStop> Stops { get; init; }

    /// <summary>The six numbers of the matrix that moves the gradient into the place of the shape.</summary>
    public double[]? Transform { get; init; }
}
