namespace Tellurian.Trains.Models.Diagrams;

/// <summary>A drawn diagram, independent of what shows it. Coordinates have y downwards, as in SVG, and may be negative.</summary>
/// <param name="Frame">The part of the plane to show.</param>
/// <param name="Background">The colour behind the shapes.</param>
/// <param name="Shapes">What is drawn, in order: a later shape covers an earlier one.</param>
public sealed record Diagram(DiagramFrame Frame, string Background, IReadOnlyList<DiagramShape> Shapes)
{
    /// <summary>Makes a diagram framed around its shapes.</summary>
    /// <param name="shapes">What is drawn, in order.</param>
    /// <param name="background">The colour behind the shapes.</param>
    /// <param name="margin">The empty space around the shapes.</param>
    public static Diagram Around(IReadOnlyList<DiagramShape> shapes, string background, double margin)
    {
        var bounds = shapes.Count == 0
            ? new DiagramFrame(0, 0, 0, 0)
            : shapes.Select(shape => shape.Bounds).Aggregate((all, next) => all.Including(next));
        return new Diagram(bounds.Expanded(margin, margin), background, shapes);
    }
}
