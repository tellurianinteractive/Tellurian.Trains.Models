namespace Tellurian.Trains.Models.Timetables;

/// <summary>
/// Track of a location that only leads to its station tracks, as a section: a <see cref="TrackPlanSegment"/> of its
/// <see cref="TopologyPlace.TrackPlan"/>. It is reserved while a train is cleared over it, and never where a train stands,
/// so <see cref="LayoutTopology.Sections"/> doesn't list it.
/// </summary>
/// <param name="LocationId">The <see cref="OperationLocation.Id"/> of the location.</param>
/// <param name="SegmentId">The <see cref="TrackPlanSegment.Id"/> of the track.</param>
public sealed record TrackLeadSection(int LocationId, int SegmentId) : TrackSection;
