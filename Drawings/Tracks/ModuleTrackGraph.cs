using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Models.Drawings;

/// <summary>
/// The drawn tracks of a module as a graph that trains run along: the centre lines of its track elements, cut wherever
/// tracks join (where their ends meet, or where an end lies on another track, as where a track drawn as a polyline
/// branches off another, spec MD-6). A route never takes a sharp turn where tracks join: leaving a join turned more
/// than <see cref="MaxTurn"/> from how it was entered is turning back or a turn no train can take, not a turnout. So a route
/// tells both how long a way through the module is, e.g. its length between its end plates (MD-10), and whether a
/// train can run it at all, e.g. from an end plate to a station track without reversing.
/// Tracks that cross without a join, as at a crossing, can't be changed between.
/// </summary>
public sealed class ModuleTrackGraph
{
    /// <summary>
    /// Degrees: the sharpest turn a route takes where tracks join. A turnout or crossing seldom parts at more than 20°;
    /// this leaves room for branches drawn as straight lines from the points.
    /// </summary>
    public const double MaxTurn = 45;

    private readonly List<Piece> _directed;

    /// <param name="drawing">The module's drawing; its track elements are read once.</param>
    public ModuleTrackGraph(ModuleDrawing drawing)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        _directed = [.. Pieces(new TrackNetwork(drawing).Lines).SelectMany(p => new[] { p, p with { Path = p.Path.Reversed() } })];
    }

    /// <summary>
    /// The shortest route from <paramref name="from"/> to <paramref name="to"/>; null when a train can't run it without
    /// turning back or taking a sharp turn. A route that starts or ends on a station track includes the whole piece of it between its joins.
    /// </summary>
    public ModuleRoute? Route(ModuleRouteEnd from, ModuleRouteEnd to)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(to);
        var (last, previous, _) = Search(from, to);
        return last is int state ? RouteTo(previous, state) : null;
    }

    /// <summary>
    /// How far, mm, a train can run from <paramref name="from"/> without turning back: the length of the shortest route to
    /// the piece of track that is farthest away. Null when no track starts there.
    /// </summary>
    public double? FarthestFrom(ModuleRouteEnd from)
    {
        ArgumentNullException.ThrowIfNull(from);
        var reached = Search(from, null).Distance.Where(double.IsFinite).ToList();
        return reached.Count == 0 ? null : reached.Max();
    }

    /// <summary>Dijkstra over the directed pieces: the first state that ends at <paramref name="to"/>, or everything reached when it is null.</summary>
    private (int? Last, int[] Previous, double[] Distance) Search(ModuleRouteEnd from, ModuleRouteEnd? to)
    {
        var distance = Enumerable.Repeat(double.PositiveInfinity, _directed.Count).ToArray();
        var previous = Enumerable.Repeat(-1, _directed.Count).ToArray();
        var queue = new PriorityQueue<int, double>();
        for (var i = 0; i < _directed.Count; i++)
        {
            if (!from.Starts(_directed[i])) continue;
            distance[i] = _directed[i].Path.Length;
            queue.Enqueue(i, distance[i]);
        }
        while (queue.TryDequeue(out var state, out var reached))
        {
            if (reached > distance[state]) continue;
            var piece = _directed[state];
            if (to?.Ends(piece) == true) return (state, previous, distance);
            var arrival = piece.Path.EndPose;
            for (var next = 0; next < _directed.Count; next++)
            {
                if (next / 2 == state / 2) continue;
                var candidate = _directed[next];
                if (!candidate.Path.Start.IsCloseTo(arrival.Position, TrackNetwork.JoinTolerance)) continue;
                if (Math.Abs((candidate.Path.StartPose.Heading - arrival.Heading).Signed.Degrees) > MaxTurn) continue;
                var total = reached + candidate.Path.Length;
                if (total >= distance[next]) continue;
                distance[next] = total;
                previous[next] = state;
                queue.Enqueue(next, total);
            }
        }
        return (null, previous, distance);
    }

    private ModuleRoute RouteTo(int[] previous, int last)
    {
        var states = new List<int>();
        for (var state = last; state >= 0; state = previous[state]) states.Add(state);
        states.Reverse();
        var pieces = states.Select(s => _directed[s]).ToList();
        var tracks = new List<int>();
        foreach (var id in pieces.Select(p => p.TrackId).OfType<int>())
        {
            if (tracks.Count == 0 || tracks[^1] != id) tracks.Add(id);
        }
        // Tracks join within the join tolerance; a short line bridges what is between them.
        var segments = new List<Segment>();
        foreach (var piece in pieces)
        {
            if (segments.Count > 0 && !segments[^1].End.IsCloseTo(piece.Path.Start)) segments.Add(new LineSegment(segments[^1].End, piece.Path.Start));
            segments.AddRange(piece.Path.Segments);
        }
        return new(new(segments), tracks);
    }

    /// <summary>The track lines cut wherever another line's end lies on them, so that every join is at the end of a piece.</summary>
    private static List<Piece> Pieces(IReadOnlyList<TrackNetwork.Line> lines)
    {
        var pieces = new List<Piece>();
        foreach (var line in lines)
        {
            var length = line.Path.Length;
            var cuts = lines.Where(other => !ReferenceEquals(other, line))
                .SelectMany(other => other.Ends)
                .Where(line.Passes)
                .Select(end => line.Path.Project(end).Distance)
                .Where(d => d > TrackNetwork.JoinTolerance && d < length - TrackNetwork.JoinTolerance)
                .Append(0).Append(length)
                .Order()
                .ToList();
            for (var i = 1; i < cuts.Count; i++)
            {
                if (cuts[i] - cuts[i - 1] > TrackNetwork.JoinTolerance) pieces.Add(new(line.Path.Between(cuts[i - 1], cuts[i]), line.TrackId));
            }
        }
        return pieces;
    }

    /// <summary>A piece of track between joins, run from its path's start to its end, and the station track it is part of.</summary>
    internal sealed record Piece(SegmentPath Path, int? TrackId);
}

/// <summary>Where a <see cref="ModuleRoute"/> starts or ends: at an end plate, or on a station track.</summary>
public abstract record ModuleRouteEnd
{
    private protected ModuleRouteEnd() { }

    /// <summary>At <paramref name="plate"/>: where a track reaches it.</summary>
    public static ModuleRouteEnd Plate(ModuleEndPlate plate)
    {
        ArgumentNullException.ThrowIfNull(plate);
        return new AtPlate(plate);
    }

    /// <summary>On the station track with id <paramref name="trackId"/> (<see cref="TrackElement"/>s that refer to it).</summary>
    public static ModuleRouteEnd Track(int trackId) => new OnTrack(trackId);

    internal abstract bool Starts(ModuleTrackGraph.Piece piece);
    internal abstract bool Ends(ModuleTrackGraph.Piece piece);

    private sealed record AtPlate(ModuleEndPlate EndPlate) : ModuleRouteEnd
    {
        internal override bool Starts(ModuleTrackGraph.Piece piece) => IsOn(piece.Path.Start);
        internal override bool Ends(ModuleTrackGraph.Piece piece) => IsOn(piece.Path.End);
        private bool IsOn(Point point) =>
            Measure.PointToSegment(point, EndPlate.LeftCorner, EndPlate.RightCorner) <= TrackNetwork.JoinTolerance;
    }

    private sealed record OnTrack(int TrackId) : ModuleRouteEnd
    {
        internal override bool Starts(ModuleTrackGraph.Piece piece) => piece.TrackId == TrackId;
        internal override bool Ends(ModuleTrackGraph.Piece piece) => piece.TrackId == TrackId;
    }
}

/// <summary>A way a train can run through a module: its centre line and the station tracks it runs along, in order.</summary>
public sealed record ModuleRoute(SegmentPath Path, IReadOnlyList<int> TrackIds)
{
    /// <summary>The length of the route, mm.</summary>
    public double Length => Path.Length;
}
