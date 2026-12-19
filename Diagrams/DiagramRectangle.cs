namespace Tellurian.Trains.Models.Diagrams;

/// <summary>A filled rectangle with an outline.</summary>
/// <param name="Area">Where it is.</param>
/// <param name="Fill">The colour inside.</param>
/// <param name="Stroke">The colour of the outline.</param>
/// <param name="StrokeWidth">The width of the outline.</param>
public sealed record DiagramRectangle(DiagramFrame Area, string Fill, string Stroke, double StrokeWidth) : DiagramShape
{
    /// <inheritdoc/>
    public override DiagramFrame Bounds => Area;
}
