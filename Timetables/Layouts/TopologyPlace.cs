namespace Tellurian.Trains.Models.Timetables;

/// <summary>An operation location in a <see cref="LayoutTopology"/>, with its tracks.</summary>
/// <param name="LocationId">The <see cref="OperationLocation.Id"/> of the location.</param>
/// <param name="Kind">What the location is.</param>
/// <param name="Name">The full name.</param>
/// <param name="Signature">The short name used in timetables.</param>
/// <param name="X">The horizontal position of its centre, in the units of <see cref="TopologyDiagram"/>.</param>
/// <param name="Y">The vertical position of its centre, downwards.</param>
/// <param name="Tracks">Its tracks in <see cref="StationTrack.DisplayOrder"/>; empty where none are recorded.</param>
public sealed record TopologyPlace(
    int LocationId,
    OperationLocationKind Kind,
    string Name,
    string Signature,
    double X,
    double Y,
    IReadOnlyList<StationTrackSection> Tracks)
{
    /// <summary>The side of the place where its signature is clearest of the lines, when it is drawn as a point.</summary>
    public TopologyLabelSide LabelSide { get; init; }

    /// <summary>
    /// How the tracks are joined, when the location's drawing is known; <see langword="null"/> when any track is taken
    /// to lead to any line.
    /// </summary>
    public TrackPlan? TrackPlan { get; init; }
}
