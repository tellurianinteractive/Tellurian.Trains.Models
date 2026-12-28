namespace Tellurian.Trains.Models.Layouts;

/// <summary>A point of a <see cref="TrackPlan"/> where tracks join, or where a track ends.</summary>
/// <param name="Id">The identity of the point within the track plan.</param>
/// <param name="X">Millimetres along the location, from its left to its right as seen from the viewing side.</param>
/// <param name="Y">Millimetres across the location, positive away from the viewer.</param>
public sealed record TrackPlanNode(int Id, double X, double Y)
{
    /// <summary>Whether the track ends at a buffer stop there.</summary>
    public bool IsBufferStop { get; init; }
}
