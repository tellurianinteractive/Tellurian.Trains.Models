using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Models.Drawings;

/// <summary>
/// Where the walking paths that belong to a module run (HP-18, <see cref="WalkingPathAttachment"/>), in the module's
/// coordinates: along a side, outside the spaces for its operators, going round them; or through a duck-under area, across
/// the track and out to where the paths along the sides run.
/// </summary>
public static class ModuleDrawingExtensionsForWalkingPaths
{
    /// <summary>A part of a side, from <see cref="From"/> to <see cref="To"/> mm along it, where operator spaces reach <see cref="Depth"/> mm out from it.</summary>
    public readonly record struct SideDepth(double From, double To, double Depth);

    extension(ModuleDrawing drawing)
    {
        /// <summary>
        /// The centre line of a walking path <paramref name="width"/> mm wide along side <paramref name="sideIndex"/>: half its
        /// width outside the side, or outside the operator spaces where there are any, stepping out round them. Null when
        /// the module has no such side.
        /// </summary>
        public Polyline? WalkingPathAlong(int sideIndex, double width)
        {
            if (drawing.SidePath(sideIndex) is not { } side) return null;
            var depths = drawing.OperatorSpaceDepths(sideIndex);
            var cuts = depths.SelectMany(d => new[] { d.From, d.To }).Append(0).Append(side.Length)
                .Select(c => Math.Clamp(c, 0, side.Length)).Order().ToList();
            // Consecutive stretches as far out from the side as each other are one.
            var stretches = new List<(double From, double To, double Depth)>();
            for (var i = 0; i + 1 < cuts.Count; i++)
            {
                if (cuts[i + 1] - cuts[i] <= Tolerance.Length) continue;
                var depth = DepthAt(depths, (cuts[i] + cuts[i + 1]) / 2);
                if (stretches.Count > 0 && Math.Abs(stretches[^1].Depth - depth) <= Tolerance.Length) stretches[^1] = stretches[^1] with { To = cuts[i + 1] };
                else stretches.Add((cuts[i], cuts[i + 1], depth));
            }
            // Outside is to the right of a side, which runs counter-clockwise round the module.
            var points = stretches.SelectMany(s => Outside(side.Between(s.From, s.To), s.Depth + width / 2));
            return new(points, isClosed: false);
        }

        /// <summary>
        /// The centre line of a walking path <paramref name="width"/> mm wide through duck-under area <paramref name="duckUnderIndex"/>:
        /// through its middle at right angles to the track there, from side to side of the module and on to where walking
        /// paths along the sides run. Null when the module has no such area.
        /// </summary>
        public Polyline? WalkingPathThrough(int duckUnderIndex, double width)
        {
            if (duckUnderIndex < 0 || duckUnderIndex >= drawing.DuckUnderAreas.Count) return null;
            var area = drawing.DuckUnderAreas[duckUnderIndex].Area.Tessellate(Tolerance.AreaChord);
            var middle = area.Bounds.Center;
            var across = Vector.FromAngle(drawing.TrackHeadingAt(middle) + Angle.Quarter);
            var reach = area.Bounds.Width + area.Bounds.Height + drawing.Sides.Sum(s => s.Path.ToPath().Bounds.Width + s.Path.ToPath().Bounds.Height);
            var (from, to) = (middle - across * reach, middle + across * reach);
            // Where the line leaves the module on each side, and how far out the path along that side runs there.
            double? before = null, after = null;
            for (var i = 0; i < drawing.Sides.Count; i++)
            {
                var side = drawing.SidePath(i);
                if (side is null) continue;
                var outline = side.Tessellate(Tolerance.AreaChord);
                var depths = drawing.OperatorSpaceDepths(i);
                foreach (var (a, b) in outline.Edges())
                {
                    if (Measure.SegmentIntersection(from, to, a, b) is not { } crossing) continue;
                    var at = (crossing - middle).Dot(across);
                    var outside = DepthAt(depths, side.Project(crossing).Distance) + width / 2;
                    if (at < 0) before = Math.Min(before ?? 0, at - outside);
                    else after = Math.Max(after ?? 0, at + outside);
                }
            }
            var (start, end) = (before ?? area.Points.Min(p => (p - middle).Dot(across)), after ?? area.Points.Max(p => (p - middle).Dot(across)));
            return new([middle + across * start, middle + across * end], isClosed: false);
        }

        /// <summary>How far out from side <paramref name="sideIndex"/> its operator spaces reach, and where along it; spaces drawn by hand belong to the side nearest them.</summary>
        public IReadOnlyList<SideDepth> OperatorSpaceDepths(int sideIndex)
        {
            if (drawing.SidePath(sideIndex) is not { } side) return [];
            var result = new List<SideDepth>();
            foreach (var space in drawing.OperatorSpaces)
            {
                var points = space.Area.Tessellate(Tolerance.AreaChord).Points;
                var owner = space.Attachment?.SideIndex ?? drawing.NearestSide(points);
                if (owner != sideIndex || points.Count == 0) continue;
                var projections = points.Select(side.Project).ToList();
                var depth = projections.Max(p => -p.Offset);
                if (depth <= Tolerance.Length) continue;
                result.Add(new(projections.Min(p => p.Distance), projections.Max(p => p.Distance), depth));
            }
            return result;
        }

        private SegmentPath? SidePath(int sideIndex)
        {
            if (sideIndex < 0 || sideIndex >= drawing.Sides.Count) return null;
            var path = drawing.Sides[sideIndex].Path.ToPath();
            return path.Length > Tolerance.Length ? path : null;
        }

        private int? NearestSide(IReadOnlyList<Point> points)
        {
            if (points.Count == 0) return null;
            var middle = new Point(points.Average(p => p.X), points.Average(p => p.Y));
            return Enumerable.Range(0, drawing.Sides.Count)
                .Select(i => (Index: i, Path: drawing.SidePath(i)))
                .Where(s => s.Path is not null)
                .Select(s => ((int?)s.Index, Distance: Math.Abs(s.Path!.Project(middle).Offset)))
                .OrderBy(s => s.Distance)
                .Select(s => s.Item1)
                .FirstOrDefault();
        }

        /// <summary>The direction of the track nearest <paramref name="point"/>: the main path's, else the nearest track's; along X without either.</summary>
        private Angle TrackHeadingAt(Point point)
        {
            if (drawing.MainPath?.ToPath() is { Length: > Tolerance.Length } main) return main.Project(point).Pose.Heading;
            var nearest = drawing.TrackElements.SelectMany(t => t.Routes()).Where(r => r.Length > Tolerance.Length)
                .Select(r => r.Project(point)).OrderBy(p => p.Pose.Position.DistanceTo(point)).Cast<PathProjection?>().FirstOrDefault();
            return nearest?.Pose.Heading ?? Angle.Zero;
        }
    }

    /// <summary>
    /// The points of a line <paramref name="distance"/> mm outside <paramref name="piece"/> of a side: exactly parallel to a side of lines and
    /// arcs that go on from each other, such as the sides of a curve, so that the paths of joined modules meet; otherwise with the corners
    /// of the side's lines mitred.
    /// </summary>
    private static IEnumerable<Point> Outside(SegmentPath piece, double distance) =>
        piece.IsTangentContinuous()
            ? piece.Offset(-distance).Tessellate(Tolerance.AreaChord).Points
            : piece.Tessellate(Tolerance.AreaChord).Offset(-distance).Points;

    private static double DepthAt(IReadOnlyList<SideDepth> depths, double along) =>
        depths.Where(d => along >= d.From - Tolerance.Length && along <= d.To + Tolerance.Length).Select(d => d.Depth).DefaultIfEmpty(0).Max();
}
