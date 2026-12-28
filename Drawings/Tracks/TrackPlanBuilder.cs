using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Models.Drawings;

/// <summary>
/// Makes the <see cref="TrackPlan"/> of a location from the drawing of its module: its tracks cut wherever they join or have
/// slips, which ways a train can run where they meet, and where they leave towards which neighbour. The tracks of a curved
/// location are laid out straight, so that a station track has the same place across the location all along.
/// </summary>
internal sealed class TrackPlanBuilder
{
    /// <summary>Degrees between the two ends of a location, from which it is laid out along its tracks rather than as it lies.</summary>
    private const double CurvedFrom = 5;

    /// <summary>Millimetres between the points where it is measured how far across the location a track runs.</summary>
    private const double SampleStep = 20;

    /// <summary>Tracks meeting at a slip.</summary>
    private const int ArmsOfSlip = 4;

    private readonly ModuleDrawing _drawing;
    private readonly Func<Guid, EndProfile?> _endProfiles;
    private readonly Func<Point, Point> _layOut;
    private readonly List<Point> _nodes = [];
    private readonly List<Piece> _pieces = [];

    private TrackPlanBuilder(ModuleDrawing drawing, Func<Guid, EndProfile?> endProfiles)
    {
        _drawing = drawing;
        _endProfiles = endProfiles;
        _layOut = LayingOut();
        AddPieces([.. new TrackNetwork(drawing).Lines.Where(line => !line.Element.IsFutureExtension && line.Path.Length > TrackNetwork.JoinTolerance)]);
    }

    /// <summary>
    /// The track plans of the locations of <paramref name="drawn"/> that are one module with drawn tracks, in the order of its modules.
    /// </summary>
    /// <param name="drawn">The layout with its drawings.</param>
    /// <param name="stretches">The stretches its lines give, which tell where the exits lead.</param>
    public static IEnumerable<TrackPlan> TrackPlansOf(LayoutDrawingContent drawn, IReadOnlyList<LineStretch> stretches)
    {
        var neighbours = new Dictionary<ExitReference, int>();
        foreach (var stretch in stretches)
        {
            neighbours[stretch.StartExit] = stretch.End.Id;
            neighbours[stretch.EndExit] = stretch.Start.Id;
        }
        return drawn.Modules
            .Where(placed => placed.Module.OperationLocation is not null)
            .GroupBy(placed => placed.Module.OperationLocation!.Id)
            .Where(modules => modules.Count() == 1)
            .Select(modules => modules.Single())
            .Where(placed => placed.Module.Drawing.TrackElements.Count > 0)
            .Select(placed =>
            {
                var plan = Build(placed.Module.Drawing, drawn.FindEndProfile, place => neighbours.TryGetValue(ExitReference.To(placed.Id, place), out var id) ? id : null);
                plan.LocationId = placed.Module.OperationLocation!.Id;
                return plan;
            });
    }

    /// <summary>The track plan of a module's drawing.</summary>
    /// <param name="drawing">The drawing.</param>
    /// <param name="endProfiles">Looks up an end profile by id.</param>
    /// <param name="neighbourAt">The id of the location that the line from an exit leads to, if any.</param>
    public static TrackPlan Build(ModuleDrawing drawing, Func<Guid, EndProfile?> endProfiles, Func<ExitPlace, int?> neighbourAt)
    {
        var builder = new TrackPlanBuilder(drawing, endProfiles);
        var exits = builder.Exits(neighbourAt);
        var passages = builder.Passages();
        builder.JoinPieces(passages, [.. exits.Select(exit => exit.NodeId)]);
        return WithLeadsApart(builder.ToTrackPlan(exits, passages));
    }

    /// <summary>A piece of track between two points; pieces that only continue each other become one.</summary>
    private sealed class Piece
    {
        public required TrackNetwork.Line Line { get; init; }
        public required int Start { get; set; }
        public required int End { get; set; }
        public required Angle StartHeading { get; init; }
        public required Angle EndHeading { get; init; }
        public required double Length { get; set; }
        public required List<double> Offsets { get; init; }
        public int? TrackId => Line.TrackId;
    }

    /// <summary>A piece at one of its ends, with the heading a train leaves the point with along it.</summary>
    private sealed record Arm(Piece Piece, Angle Heading);

    private sealed record Passage(int Node, Piece First, Piece Second);

    private void AddPieces(IReadOnlyList<TrackNetwork.Line> lines)
    {
        foreach (var line in lines)
        {
            var length = line.Path.Length;
            var cuts = lines.Where(other => !ReferenceEquals(other, line)).SelectMany(other => other.Ends)
                .Concat(_drawing.CrossingSlips.Select(slip => slip.At))
                .Where(line.Passes)
                .Select(point => line.Path.Project(point).Distance)
                .Where(distance => distance > TrackNetwork.JoinTolerance && distance < length - TrackNetwork.JoinTolerance)
                .Append(0).Append(length)
                .Order()
                .ToList();
            var from = cuts[0];
            foreach (var to in cuts.Skip(1))
            {
                if (to - from <= TrackNetwork.JoinTolerance) continue;
                AddPiece(line, line.Path.Between(from, to));
                from = to;
            }
        }
    }

    private void AddPiece(TrackNetwork.Line line, SegmentPath path)
    {
        var steps = Math.Max(1, (int)Math.Round(path.Length / SampleStep));
        var piece = new Piece
        {
            Line = line,
            Start = NodeAt(path.Start),
            End = NodeAt(path.End),
            StartHeading = path.StartPose.Heading,
            EndHeading = path.EndPose.Heading + Angle.Half,
            Length = path.Length,
            Offsets = [.. Enumerable.Range(0, steps).Select(i => _layOut(path.PoseAt((i + 0.5) * path.Length / steps).Position).Y)],
        };
        if (piece.Start != piece.End) _pieces.Add(piece);
    }

    private int NodeAt(Point position)
    {
        var index = _nodes.FindIndex(node => node.IsCloseTo(position, TrackNetwork.JoinTolerance));
        if (index >= 0) return index;
        _nodes.Add(position);
        return _nodes.Count - 1;
    }

    private List<Passage> Passages()
    {
        var passages = new List<Passage>();
        for (var node = 0; node < _nodes.Count; node++)
        {
            var arms = _pieces.Where(p => p.Start == node).Select(p => new Arm(p, p.StartHeading))
                .Concat(_pieces.Where(p => p.End == node).Select(p => new Arm(p, p.EndHeading)))
                .OrderBy(arm => arm.Heading.Normalized.Degrees)
                .ToList();
            var slip = arms.Count == ArmsOfSlip ? _drawing.CrossingSlips.Find(s => s.At.IsCloseTo(_nodes[node], TrackNetwork.JoinTolerance)) : null;
            passages.AddRange((slip is null ? Joined(arms) : Slipped(arms, slip)).Select(pair => new Passage(node, pair.First, pair.Second)));
        }
        return passages;
    }

    /// <summary>Where tracks join, a train can go on along every track that isn't a sharp turn.</summary>
    private static IEnumerable<(Piece First, Piece Second)> Joined(List<Arm> arms) =>
        from i in Enumerable.Range(0, arms.Count)
        from j in Enumerable.Range(i + 1, arms.Count - i - 1)
        where Math.Abs((arms[j].Heading - arms[i].Heading - Angle.Half).Signed.Degrees) <= ModuleTrackGraph.MaxTurn
        select (arms[i].Piece, arms[j].Piece);

    /// <summary>
    /// At a slip, a train goes straight on, or through a slip: between the two tracks on either side of an obtuse angle that
    /// has one. The arms are in order round the point, so opposite ones are two apart.
    /// </summary>
    private static IEnumerable<(Piece First, Piece Second)> Slipped(List<Arm> arms, CrossingSlips slip)
    {
        yield return (arms[0].Piece, arms[2].Piece);
        yield return (arms[1].Piece, arms[3].Piece);
        var angles = Enumerable.Range(0, ArmsOfSlip)
            .Select(i => (First: arms[i], Second: arms[(i + 1) % ArmsOfSlip]))
            .Select(pair => (pair.First, pair.Second, Size: (pair.Second.Heading - pair.First.Heading).Normalized.Degrees))
            .OrderByDescending(angle => angle.Size)
            .Take(2)
            .ToList();
        var withSlip = slip.IsDouble ? angles : [angles.MinBy(angle => Math.Abs((new Angle(angle.First.Heading.Degrees + angle.Size / 2) - new Angle(slip.Toward)).Signed.Degrees))];
        foreach (var angle in withSlip) yield return (angle.First.Piece, angle.Second.Piece);
    }

    /// <summary>Where two pieces of the same track only continue each other, they become one.</summary>
    private void JoinPieces(List<Passage> passages, HashSet<int> kept)
    {
        for (var node = 0; node < _nodes.Count; node++)
        {
            if (kept.Contains(node)) continue;
            if (_pieces.Where(p => p.Start == node || p.End == node).ToList() is not [var first, var second] || first.TrackId != second.TrackId) continue;
            if (passages.Where(p => p.Node == node).ToList() is not [var passage]) continue;
            var (start, end) = (first.Start == node ? first.End : first.Start, second.Start == node ? second.End : second.Start);
            if (start == end) continue;
            passages.Remove(passage);
            _pieces.Remove(second);
            (first.Start, first.End) = (start, end);
            first.Length += second.Length;
            first.Offsets.AddRange(second.Offsets);
            for (var i = 0; i < passages.Count; i++)
            {
                if (ReferenceEquals(passages[i].First, second)) passages[i] = passages[i] with { First = first };
                if (ReferenceEquals(passages[i].Second, second)) passages[i] = passages[i] with { Second = first };
            }
        }
    }

    /// <summary>
    /// Where tracks reach an exit. Only those at the track positions of its end profile continue on the line, when the
    /// drawing has any there; a track that ends beside them leads to no neighbour.
    /// </summary>
    private List<TrackPlanExit> Exits(Func<ExitPlace, int?> neighbourAt)
    {
        var exits = new List<TrackPlanExit>();
        var ends = _nodes.Index()
            .Where(node => _pieces.Exists(p => p.Start == node.Index || p.End == node.Index))
            .Select(node => (Id: node.Index, Position: node.Item, Exit: ExitAt(node.Item)))
            .Where(node => node.Exit is not null);
        foreach (var nodes in ends.GroupBy(node => node.Exit!))
        {
            var positions = nodes.Key.EndProfileFrom(_endProfiles) is { } profile ? ModuleGeometry.TrackPositions(nodes.Key, profile) : [];
            var fromLeft = nodes.OrderByDescending(node => AcrossOf(nodes.Key, node.Position)).ToList();
            var onLine = fromLeft.Where(node => positions.Any(p => p.Position.IsCloseTo(node.Position, FitTolerances.Default.Joint))).ToList();
            if (onLine.Count == 0) onLine = fromLeft;
            var neighbourId = ExitPlace.Of(_drawing, nodes.Key) is { } place ? neighbourAt(place) : null;
            exits.AddRange(onLine.Select((node, index) => new TrackPlanExit(node.Id, nodes.Key.Direction) { NeighbourId = neighbourId, TrackFromLeft = index + 1 }));
            exits.AddRange(fromLeft.Except(onLine).Select((node, index) => new TrackPlanExit(node.Id, nodes.Key.Direction) { TrackFromLeft = onLine.Count + index + 1 }));
        }
        return exits;
    }

    /// <summary>The exit a track leaves by at a point; where several share an end plate, the one it is closest to.</summary>
    private ModuleExit? ExitAt(Point point) =>
        _drawing.Exits
            .Where(exit => Math.Abs((point - exit.Pose.Position).Dot(exit.Pose.Forward)) <= TrackNetwork.JoinTolerance && IsWithinPlate(exit, point))
            .MinBy(exit => Math.Abs(AcrossOf(exit, point)));

    private bool IsWithinPlate(ModuleExit exit, Point point)
    {
        if (exit.PlateId is { } plateId && _drawing.EndPlate(plateId) is { } plate)
            return Math.Abs((point - plate.Pose.Position).Dot(plate.Pose.Left)) <= plate.Width / 2 + TrackNetwork.JoinTolerance;
        return exit.EndProfileFrom(_endProfiles) is not { } profile || Math.Abs(AcrossOf(exit, point)) <= EndProfileAnalysis.PlateWidth(profile) / 2 + TrackNetwork.JoinTolerance;
    }

    /// <summary>Millimetres to the left of the exit's middle, as seen by a train leaving.</summary>
    private static double AcrossOf(ModuleExit exit, Point point) => (point - exit.Pose.Position).Dot(exit.Pose.Left);

    /// <summary>
    /// How a point of the drawing is laid out: X from the left end to the right end, Y away from the viewer. A location whose
    /// ends aren't in line is followed along its main path, or else along its tracks.
    /// </summary>
    private Func<Point, Point> LayingOut()
    {
        var left = _drawing.Exits.Find(exit => exit.Direction == ExitSide.Left);
        var right = _drawing.Exits.Find(exit => exit.Direction == ExitSide.Right);
        if (left is not null && right is not null
            && Math.Abs((right.Pose.Heading - left.Pose.Heading - Angle.Half).Signed.Degrees) > CurvedFrom
            && ModuleTrackPath.Of(_drawing) is { } path)
        {
            var along = path.Start.DistanceTo(left.Pose.Position) <= path.End.DistanceTo(left.Pose.Position) ? path : path.Reversed();
            return point => along.Project(point) is var projection ? new(projection.Distance, projection.Offset) : point;
        }
        var heading = right?.Pose.Heading ?? (left is null ? Angle.Zero : left.Pose.Heading + Angle.Half);
        var forward = Vector.FromAngle(heading);
        return point => new((point - Point.Origin).Dot(forward), (point - Point.Origin).Dot(forward.LeftNormal));
    }

    private TrackPlan ToTrackPlan(List<TrackPlanExit> exits, List<Passage> passages)
    {
        var bufferStops = _drawing.TrackElements.OfType<BufferStop>().SelectMany(stop => stop.ConnectionPoints()).Select(pose => pose.Position).ToList();
        var used = _pieces.SelectMany(p => new[] { p.Start, p.End }).ToHashSet();
        var ids = _pieces.Index().ToDictionary(p => p.Item, p => p.Index + 1);
        return new()
        {
            Nodes = [.. _nodes.Index().Where(node => used.Contains(node.Index)).Select(node => (node.Index, node.Item, At: _layOut(node.Item))).Select(node =>
                new TrackPlanNode(node.Index + 1, Math.Round(node.At.X), Math.Round(node.At.Y)) { IsBufferStop = bufferStops.Exists(stop => stop.IsCloseTo(node.Item, TrackNetwork.JoinTolerance)) })],
            Segments = [.. _pieces.Select(p => new TrackPlanSegment(ids[p], p.Start + 1, p.End + 1) { StationTrackId = p.TrackId, Length = Math.Round(p.Length), Y = Math.Round(p.Offsets.Order().ElementAt(p.Offsets.Count / 2)) })],
            Passages = [.. passages.Select(p => new TrackPassage(p.Node + 1, ids[p.First], ids[p.Second]))],
            Exits = [.. exits.Select(exit => exit with { NodeId = exit.NodeId + 1 })],
        };
    }

    /// <summary>
    /// A track drawn as one line from end to end is linked as a whole, also where it is the way in to other tracks. Those
    /// parts are no longer the station track: what trains run over from the longest part of another track to an exit. The
    /// longest part of a track always stays, also when another track is reached over it.
    /// </summary>
    private static TrackPlan WithLeadsApart(TrackPlan plan)
    {
        var longest = plan.Segments
            .Where(segment => segment.StationTrackId is not null)
            .GroupBy(segment => segment.StationTrackId!.Value)
            .ToDictionary(track => track.Key, track => track.MaxBy(segment => segment.Length)!.Id);
        // Each exit by itself, and only the longest part of each track to start from.
        var search = plan.Copy();
        search.Exits = [.. plan.Exits.Select((exit, index) => exit with { NeighbourId = index })];
        search.Segments = [.. plan.Segments.Select(s => longest.ContainsValue(s.Id) ? s : s with { StationTrackId = null })];
        var leads = longest.Keys
            .SelectMany(trackId => Enumerable.Range(0, plan.Exits.Count)
                .SelectMany(exit => search.PathBetween(trackId, exit) ?? [])
                .Select(segmentId => (trackId, segmentId)))
            .ToLookup(lead => lead.segmentId, lead => lead.trackId);
        plan.Segments = [.. plan.Segments.Select(s => s.StationTrackId is int own && !longest.ContainsValue(s.Id) && leads[s.Id].Any(trackId => trackId != own) ? s with { StationTrackId = null } : s)];
        return plan;
    }
}
