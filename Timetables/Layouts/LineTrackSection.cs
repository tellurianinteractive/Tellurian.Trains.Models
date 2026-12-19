namespace Tellurian.Trains.Models.Timetables;

/// <summary>
/// One track of the line between two neighbouring locations, as a section. A block signal is a location of its own,
/// so a section never reaches past one.
/// </summary>
/// <param name="FromLocationId">The <see cref="OperationLocation.Id"/> of the location the line is recorded from.</param>
/// <param name="ToLocationId">The <see cref="OperationLocation.Id"/> of the location the line is recorded to.</param>
/// <param name="TrackNumber">Which track it is, counted from 1 on the left, looking from the first location to the second.</param>
public sealed record LineTrackSection(int FromLocationId, int ToLocationId, int TrackNumber) : TrackSection;
