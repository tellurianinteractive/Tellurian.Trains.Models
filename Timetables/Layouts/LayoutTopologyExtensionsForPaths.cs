namespace Tellurian.Trains.Models.Timetables;

/// <summary>
/// Which ways trains can run between station tracks and lines, for the places whose <see cref="TopologyPlace.TrackPlan"/>
/// is known.
/// </summary>
public static class LayoutTopologyExtensionsForPaths
{
    extension(LayoutTopology topology)
    {
        /// <summary>
        /// The track a train runs over between a station track and a track of a line, in order from the station track;
        /// <see langword="null"/> when there is no way, or it isn't known.
        /// </summary>
        /// <param name="track">The station track.</param>
        /// <param name="lineTrack">The track of a line that the place is at one end of.</param>
        public IReadOnlyList<TrackLeadSection>? PathBetween(StationTrackSection track, LineTrackSection lineTrack)
        {
            ArgumentNullException.ThrowIfNull(track);
            ArgumentNullException.ThrowIfNull(lineTrack);
            return topology.ExitOf(track, lineTrack) is var (plan, neighbourId, trackFromLeft)
                && plan.PathBetween(track.StationTrackId, neighbourId, trackFromLeft) is { } path
                ? [.. path.Select(segmentId => new TrackLeadSection(track.LocationId, segmentId))]
                : null;
        }

        /// <summary>
        /// Whether a train can run between a station track and a track of a line without turning back; <see langword="null"/>
        /// when that isn't known.
        /// </summary>
        /// <param name="track">The station track.</param>
        /// <param name="lineTrack">The track of a line that the place is at one end of.</param>
        public bool? IsReachable(StationTrackSection track, LineTrackSection lineTrack)
        {
            ArgumentNullException.ThrowIfNull(track);
            ArgumentNullException.ThrowIfNull(lineTrack);
            return topology.ExitOf(track, lineTrack) is var (plan, neighbourId, trackFromLeft)
                ? plan.IsReachable(track.StationTrackId, neighbourId, trackFromLeft)
                : null;
        }

        // Line tracks are counted from the left looking from the first location, those of a track plan looking out from its
        // own. Where the drawing has another number of tracks towards the neighbour than the line, which is which isn't
        // known, and any of them will do.
        private (TrackPlan Plan, int NeighbourId, int? TrackFromLeft)? ExitOf(StationTrackSection track, LineTrackSection lineTrack)
        {
            var isFirst = lineTrack.FromLocationId == track.LocationId;
            if (!isFirst && lineTrack.ToLocationId != track.LocationId) return null;
            if (topology.PlaceOf(track.LocationId)?.TrackPlan is not { } plan) return null;
            if (topology.LineBetween(lineTrack.FromLocationId, lineTrack.ToLocationId) is not { } line) return null;
            var neighbourId = isFirst ? lineTrack.ToLocationId : lineTrack.FromLocationId;
            var isSameCount = plan.Exits.Count(exit => exit.NeighbourId == neighbourId) == line.Tracks.Count;
            return (plan, neighbourId, !isSameCount ? null : isFirst ? lineTrack.TrackNumber : line.Tracks.Count + 1 - lineTrack.TrackNumber);
        }
    }
}
