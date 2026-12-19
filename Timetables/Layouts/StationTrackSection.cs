namespace Tellurian.Trains.Models.Timetables;

/// <summary>A track of a location, as a section.</summary>
/// <param name="LocationId">The <see cref="OperationLocation.Id"/> of the location.</param>
/// <param name="StationTrackId">The <see cref="StationTrack.Id"/> of the track.</param>
/// <param name="Designation">What the track is called, e.g. "1".</param>
public sealed record StationTrackSection(int LocationId, int StationTrackId, string Designation) : TrackSection;
