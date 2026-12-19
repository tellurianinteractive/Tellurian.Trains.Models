namespace Tellurian.Trains.Models.Diagrams;

/// <summary>A filled circle with an outline.</summary>
/// <param name="X">The horizontal position of the centre.</param>
/// <param name="Y">The vertical position of the centre.</param>
/// <param name="Radius">The radius.</param>
/// <param name="Fill">The colour inside.</param>
/// <param name="Stroke">The colour of the outline.</param>
/// <param name="StrokeWidth">The width of the outline.</param>
public sealed record DiagramCircle(double X, double Y, double Radius, string Fill, string Stroke, double StrokeWidth) : DiagramShape
{
    /// <inheritdoc/>
    public override DiagramFrame Bounds => new(X - Radius, Y - Radius, 2 * Radius, 2 * Radius);
}
