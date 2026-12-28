namespace Tellurian.Trains.Models.Layouts;

/// <summary>Which ways trains can run through a <see cref="TrackPlan"/>.</summary>
public static class TrackPlanExtensionsForPaths
{
    extension(TrackPlan plan)
    {
        /// <summary>Whether the station track is linked to track of the drawing, so that its paths can be told.</summary>
        /// <param name="stationTrackId">The <see cref="StationTrack.Id"/> of the track.</param>
        public bool HasTrack(int stationTrackId) => plan.Segments.Any(segment => segment.StationTrackId == stationTrackId);

        /// <summary>
        /// The segments a train runs over between a station track and the line to a neighbour, in order from the station
        /// track and without the station track itself; <see langword="null"/> when it can't get there without turning back.
        /// </summary>
        /// <param name="stationTrackId">The <see cref="StationTrack.Id"/> of the track.</param>
        /// <param name="neighbourId">The <see cref="OperationLocation.Id"/> of the neighbouring location.</param>
        /// <param name="trackFromLeft">Which track of the line (<see cref="TrackPlanExit.TrackFromLeft"/>); any when not given.</param>
        public IReadOnlyList<int>? PathBetween(int stationTrackId, int neighbourId, int? trackFromLeft = null)
        {
            var exits = plan.ExitNodesTo(neighbourId, trackFromLeft);
            var starts = plan.Segments.Where(segment => segment.StationTrackId == stationTrackId)
                .SelectMany(segment => new[] { new Run(segment, true), new Run(segment, false) });
            return plan.Shortest(starts, (run, _) => exits.Contains(run.ToId), _ => false) is { } path
                ? [.. path.Where(run => run.Segment.StationTrackId != stationTrackId).Select(run => run.Segment.Id)]
                : null;
        }

        /// <summary>
        /// Whether a train can run between a station track and the line to a neighbour; <see langword="null"/> when that
        /// can't be told, since the track isn't linked or no track of the drawing leads to the neighbour.
        /// </summary>
        /// <param name="stationTrackId">The <see cref="StationTrack.Id"/> of the track.</param>
        /// <param name="neighbourId">The <see cref="OperationLocation.Id"/> of the neighbouring location.</param>
        /// <param name="trackFromLeft">Which track of the line (<see cref="TrackPlanExit.TrackFromLeft"/>); any when not given.</param>
        public bool? IsReachable(int stationTrackId, int neighbourId, int? trackFromLeft = null) =>
            !plan.HasTrack(stationTrackId) || plan.ExitNodesTo(neighbourId, trackFromLeft).Count == 0
                ? null
                : plan.PathBetween(stationTrackId, neighbourId, trackFromLeft) is not null;

        /// <summary>
        /// Whether a train can run from one neighbour to another over a station track without turning back;
        /// <see langword="null"/> when that can't be told.
        /// </summary>
        /// <param name="stationTrackId">The <see cref="StationTrack.Id"/> of the track.</param>
        /// <param name="fromNeighbourId">The <see cref="OperationLocation.Id"/> of the location the train comes from.</param>
        /// <param name="toNeighbourId">The <see cref="OperationLocation.Id"/> of the location it goes to.</param>
        public bool? IsThrough(int stationTrackId, int fromNeighbourId, int toNeighbourId)
        {
            var from = plan.ExitNodesTo(fromNeighbourId, null);
            var to = plan.ExitNodesTo(toNeighbourId, null);
            if (!plan.HasTrack(stationTrackId) || from.Count == 0 || to.Count == 0) return null;
            var starts = plan.Segments.SelectMany(segment => new[] { new Run(segment, true), new Run(segment, false) })
                .Where(run => from.Contains(run.FromId));
            return plan.Shortest(starts, (run, isOver) => isOver && to.Contains(run.ToId), segment => segment.StationTrackId == stationTrackId) is not null;
        }

        private HashSet<int> ExitNodesTo(int neighbourId, int? trackFromLeft) =>
            [.. plan.Exits
                .Where(exit => exit.NeighbourId == neighbourId && (trackFromLeft is null || exit.TrackFromLeft == trackFromLeft))
                .Select(exit => exit.NodeId)];

        // Dijkstra over segments with the way they are run, and whether the wanted track has been run over.
        private List<Run>? Shortest(IEnumerable<Run> starts, Func<Run, bool, bool> isAtEnd, Func<TrackPlanSegment, bool> isWanted)
        {
            var segments = plan.Segments.ToDictionary(segment => segment.Id);
            var passages = plan.Passages
                .SelectMany(passage => new[] { (passage.NodeId, From: passage.FirstId, To: passage.SecondId), (passage.NodeId, From: passage.SecondId, To: passage.FirstId) })
                .ToLookup(passage => (passage.NodeId, passage.From), passage => passage.To);
            var distances = new Dictionary<(Run Run, bool IsOver), double>();
            var previous = new Dictionary<(Run Run, bool IsOver), (Run Run, bool IsOver)>();
            var queue = new PriorityQueue<(Run Run, bool IsOver), double>();
            foreach (var start in starts) Offer((start, isWanted(start.Segment)), start.Segment.Length, null);
            while (queue.TryDequeue(out var state, out var distance))
            {
                if (distance > distances[state]) continue;
                if (isAtEnd(state.Run, state.IsOver)) return PathTo(state);
                foreach (var nextId in passages[(state.Run.ToId, state.Run.Segment.Id)])
                {
                    if (!segments.TryGetValue(nextId, out var next)) continue;
                    Offer((new Run(next, next.StartId == state.Run.ToId), state.IsOver || isWanted(next)), distance + next.Length, state);
                }
            }
            return null;

            void Offer((Run Run, bool IsOver) state, double distance, (Run Run, bool IsOver)? from)
            {
                if (distances.TryGetValue(state, out var known) && known <= distance) return;
                distances[state] = distance;
                if (from is { } before) previous[state] = before;
                queue.Enqueue(state, distance);
            }

            List<Run> PathTo((Run Run, bool IsOver) state)
            {
                var path = new List<Run> { state.Run };
                while (previous.TryGetValue(state, out state)) path.Insert(0, state.Run);
                return path;
            }
        }
    }

    /// <summary>A segment run from one end to the other.</summary>
    private readonly record struct Run(TrackPlanSegment Segment, bool IsForward)
    {
        public int FromId => IsForward ? Segment.StartId : Segment.EndId;
        public int ToId => IsForward ? Segment.EndId : Segment.StartId;
    }
}
