using Tellurian.Trains.Models.Timetables;

namespace Tellurian.Trains.Models.Diagrams;

/// <summary>
/// A way to draw the topology of a layout. The style decides everything that is seen: how places, lines, names and
/// trains look, in which colours and fonts, and where a line meets a place.
/// </summary>
public interface IDiagramStyle
{
    /// <summary>The name the style is chosen by. It is not translated.</summary>
    public string Name { get; }

    /// <summary>Draws the topology.</summary>
    /// <param name="topology">The places and lines to draw.</param>
    /// <param name="content">What is known about the sections; a style for a plan on paper leaves it out.</param>
    public Diagram Draw(LayoutTopology topology, DiagramContent content);
}
