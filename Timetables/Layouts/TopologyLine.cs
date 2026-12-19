namespace Tellurian.Trains.Models.Timetables;

/// <summary>The line between two neighbouring locations in a <see cref="LayoutTopology"/>, with its parallel tracks.</summary>
/// <param name="FromLocationId">The <see cref="OperationLocation.Id"/> of the location the line is recorded from.</param>
/// <param name="ToLocationId">The <see cref="OperationLocation.Id"/> of the location the line is recorded to.</param>
/// <param name="Tracks">
/// The tracks from left to right, looking from the first location to the second. There is always at least one.
/// </param>
/// <param name="TrafficSide">The side trains keep to where there are several tracks.</param>
/// <param name="TimetableStretchIds">The ids of the timetable stretches running over the line, in order.</param>
/// <param name="Colors">The colours of those timetable stretches, in the same order.</param>
public sealed record TopologyLine(
    int FromLocationId,
    int ToLocationId,
    IReadOnlyList<LineTrackSection> Tracks,
    TrafficSide TrafficSide,
    IReadOnlyList<int> TimetableStretchIds,
    IReadOnlyList<string> Colors)
{
    /// <summary>Whether the line joins the two locations, whichever way round it is recorded.</summary>
    /// <param name="locationId">The id of one of the locations.</param>
    /// <param name="otherLocationId">The id of the other location.</param>
    public bool Joins(int locationId, int otherLocationId) =>
        (FromLocationId == locationId && ToLocationId == otherLocationId) ||
        (FromLocationId == otherLocationId && ToLocationId == locationId);

    /// <summary>
    /// The track a train leaving the given location uses by the <see cref="TrafficSide"/>: the outermost on that side,
    /// seen in its direction of travel.
    /// </summary>
    /// <param name="locationId">The id of the location at the end the train comes from.</param>
    /// <exception cref="ArgumentException">The line has no end at the location.</exception>
    public LineTrackSection TrackFrom(int locationId)
    {
        if (locationId != FromLocationId && locationId != ToLocationId)
            throw new ArgumentException($"The line {FromLocationId}–{ToLocationId} has no end at location {locationId}.", nameof(locationId));
        var isAsRecorded = locationId == FromLocationId;
        var isLeftHand = TrafficSide is TrafficSide.LeftHand;
        return isAsRecorded == isLeftHand ? Tracks[0] : Tracks[^1];
    }
}
