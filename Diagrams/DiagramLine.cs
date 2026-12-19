namespace Tellurian.Trains.Models.Diagrams;

/// <summary>A straight line.</summary>
/// <param name="X1">The horizontal position of one end.</param>
/// <param name="Y1">The vertical position of one end.</param>
/// <param name="X2">The horizontal position of the other end.</param>
/// <param name="Y2">The vertical position of the other end.</param>
/// <param name="Color">The colour.</param>
/// <param name="Width">The width.</param>
public sealed record DiagramLine(double X1, double Y1, double X2, double Y2, string Color, double Width) : DiagramShape
{
    /// <summary>Whether the ends are round and reach half the width further; otherwise they are cut straight.</summary>
    public bool HasRoundEnds { get; init; }

    /// <summary>The lengths of dashes and gaps, as in SVG's <c>stroke-dasharray</c>; <see langword="null"/> for a solid line.</summary>
    public string? Dashes { get; init; }

    /// <summary>How far into the dashes the line begins.</summary>
    public double DashOffset { get; init; }

    /// <inheritdoc/>
    public override DiagramFrame Bounds => DiagramFrame.Between(X1, Y1, X2, Y2);
}
