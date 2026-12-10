namespace Tellurian.Trains.Models.Timetables;

/// <summary>
/// The time a train takes along a <see cref="StationTrack"/>, which adds to the running time of the legs into and out of
/// the station (see <c>TrainExtensions.ScheduledLegMinutes</c>).
/// </summary>
/// <remarks>
/// A train runs the track's <see cref="StationTrack.Length"/> at the lower of its own speed and the track's
/// <see cref="StationTrack.SpeedLimit"/>, so arriving on or leaving from a slow siding takes longer than using a main
/// track. That time is split at the station's midpoint: the part before it belongs to the leg arriving at the station,
/// the part after it to the leg departing from it.
/// </remarks>
public static class StationTrackTiming
{
    /// <summary>
    /// Where a station's midpoint lies along its tracks, as the share of a track run before it: halfway. A station drawn
    /// in Module Draw has a midpoint of its own, halfway by default, which can take this place later.
    /// </summary>
    public const double DefaultMidpoint = 0.5;

    /// <summary>The share of a station track's time that belongs to the leg arriving at the station.</summary>
    /// <param name="track">The track the train stands on or runs through.</param>
    public static double ArrivingShare(StationTrack track)
    {
        ArgumentNullException.ThrowIfNull(track);
        return DefaultMidpoint;
    }

    /// <summary>The share of a station track's time that belongs to the leg departing from the station.</summary>
    /// <param name="track">The track the train stands on or runs through.</param>
    public static double DepartingShare(StationTrack track) => 1 - ArrivingShare(track);
}
