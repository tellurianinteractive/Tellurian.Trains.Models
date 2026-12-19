namespace Tellurian.Trains.Models.Diagrams;

/// <summary>The styles in this package.</summary>
public static class DiagramStyles
{
    /// <summary>
    /// The plan on white, for paper and for arranging it: each place a circle with its signature, each line in the
    /// colours of the timetable stretches running over it. It shows neither trains nor the states of sections.
    /// </summary>
    public static IDiagramStyle Print { get; } = new PrintStyle();
}
