namespace Tellurian.Trains.Models.Layouts;

/// <summary>A piece of track of a <see cref="TrackPlan"/> between two points, with nothing joining it on the way.</summary>
/// <param name="Id">The identity of the segment within the track plan.</param>
/// <param name="StartId">The <see cref="TrackPlanNode.Id"/> of the point at one end.</param>
/// <param name="EndId">The <see cref="TrackPlanNode.Id"/> of the point at the other end.</param>
public sealed record TrackPlanSegment(int Id, int StartId, int EndId)
{
    /// <summary>
    /// The <see cref="StationTrack.Id"/> of the track the segment is; <see langword="null"/> for track that only leads to
    /// station tracks, and for track that isn't linked to one in the drawing.
    /// </summary>
    public int? StationTrackId { get; init; }

    /// <summary>The length in millimetres.</summary>
    public double Length { get; init; }

    /// <summary>Where across the location most of the segment runs, in the measure of <see cref="TrackPlanNode.Y"/>.</summary>
    public double Y { get; init; }
}
