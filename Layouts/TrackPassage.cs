namespace Tellurian.Trains.Models.Layouts;

/// <summary>
/// That a train can run from one segment to another where they meet, either way, without turning back. Points have two
/// passages, a flat crossing two, a single slip three and a double slip four.
/// </summary>
/// <param name="NodeId">The <see cref="TrackPlanNode.Id"/> of the point where the segments meet.</param>
/// <param name="FirstId">The <see cref="TrackPlanSegment.Id"/> of one of the segments.</param>
/// <param name="SecondId">The <see cref="TrackPlanSegment.Id"/> of the other segment.</param>
public sealed record TrackPassage(int NodeId, int FirstId, int SecondId);
