namespace Tellurian.Trains.Models.Diagrams;

/// <summary>Something drawn in a <see cref="Diagram"/>.</summary>
public closed record DiagramShape
{
    /// <summary>The space the shape takes, without the width of its stroke.</summary>
    public abstract DiagramFrame Bounds { get; }
}
