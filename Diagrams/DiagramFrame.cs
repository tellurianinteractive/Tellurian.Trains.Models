namespace Tellurian.Trains.Models.Diagrams;

/// <summary>An upright rectangle in a diagram.</summary>
/// <param name="X">The left edge.</param>
/// <param name="Y">The top edge.</param>
/// <param name="Width">The width.</param>
/// <param name="Height">The height.</param>
public sealed record DiagramFrame(double X, double Y, double Width, double Height)
{
    /// <summary>The smallest frame around two corners, given in any order.</summary>
    /// <param name="x1">The horizontal position of one corner.</param>
    /// <param name="y1">The vertical position of one corner.</param>
    /// <param name="x2">The horizontal position of the other corner.</param>
    /// <param name="y2">The vertical position of the other corner.</param>
    public static DiagramFrame Between(double x1, double y1, double x2, double y2) =>
        new(Math.Min(x1, x2), Math.Min(y1, y2), Math.Abs(x2 - x1), Math.Abs(y2 - y1));

    /// <summary>The smallest frame around this one and another.</summary>
    /// <param name="other">The other frame.</param>
    public DiagramFrame Including(DiagramFrame other) => Between(
        Math.Min(X, other.X),
        Math.Min(Y, other.Y),
        Math.Max(X + Width, other.X + other.Width),
        Math.Max(Y + Height, other.Y + other.Height));

    /// <summary>The frame with more space around it.</summary>
    /// <param name="dx">How much further it reaches to the left and to the right.</param>
    /// <param name="dy">How much further it reaches up and down.</param>
    public DiagramFrame Expanded(double dx, double dy) => new(X - dx, Y - dy, Width + (2 * dx), Height + (2 * dy));
}
