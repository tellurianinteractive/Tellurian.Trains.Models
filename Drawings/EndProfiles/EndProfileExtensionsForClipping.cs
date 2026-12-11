using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Models.Drawings;

/// <summary>
/// The part of an end profile that is on an end plate (<see cref="PlateSpan"/>): what is drawn of it in a module and what
/// counts when two ends are checked for fit. The tracks are kept as they are, so a track beyond the plate is still seen.
/// </summary>
public static class EndProfileExtensionsForClipping
{
    extension(EndProfile profile)
    {
        /// <summary>
        /// The profile cut at the ends of <paramref name="span"/>: its outline and ground line cut there (as polylines), and only
        /// the screw holes whose centres are on the plate. The profile itself when all of it is on the plate.
        /// </summary>
        public EndProfile ClippedTo(PlateSpan span)
        {
            var outline = profile.Outline?.Tessellate();
            var ground = profile.GroundLine?.Tessellate();
            if (Within(outline, span) && Within(ground, span) && profile.ScrewHoles.All(h => span.Contains(h.Center.X))) return profile;
            return profile.With(p =>
            {
                p.Plate = null;
                p.Outline = outline is null ? null : WithoutRepeats(ClippedPolygon(outline.Points, span), isClosed: true) is { Count: >= 3 } polygon && Math.Abs(new Polyline(polygon, isClosed: true).SignedArea) > Tolerance.Length ? PathDrawing.Polyline(polygon, isClosed: true) : null;
                p.GroundLine = ground is null ? null : WithoutRepeats(LongestPart(ground.Points, span), isClosed: false) is { Count: >= 2 } line ? PathDrawing.Polyline(line) : null;
                p.ScrewHoles = [.. profile.ScrewHoles.Where(h => span.Contains(h.Center.X))];
            });
        }

        /// <summary>The profile cut to <paramref name="span"/>, or the profile itself when there is none.</summary>
        public EndProfile ClippedTo(PlateSpan? span) =>
            span is { } given ? profile.ClippedTo(given) : profile;
    }

    private static bool Within(Polyline? line, PlateSpan span) =>
        line is null || line.Points.Count == 0 || (span.Contains(line.Bounds.Min.X) && span.Contains(line.Bounds.Max.X));

    /// <summary>A closed polygon cut to the strip between the span's ends (Sutherland–Hodgman, one edge of the strip at a time).</summary>
    private static List<Point> ClippedPolygon(IReadOnlyList<Point> points, PlateSpan span)
    {
        var left = Clip(points, p => p.X >= span.From, span.From);
        return Clip(left, p => p.X <= span.To, span.To);

        static List<Point> Clip(IReadOnlyList<Point> polygon, Func<Point, bool> inside, double x)
        {
            var result = new List<Point>();
            for (var i = 0; i < polygon.Count; i++)
            {
                var current = polygon[i];
                var previous = polygon[(i + polygon.Count - 1) % polygon.Count];
                var (currentIn, previousIn) = (inside(current), inside(previous));
                if (currentIn != previousIn) result.Add(AtX(previous, current, x));
                if (currentIn) result.Add(current);
            }
            return result;
        }
    }

    /// <summary>
    /// The longest stretch of an open polyline within the span, cut where it leaves it. A ground line normally runs from
    /// one side to the other, so there is one.
    /// </summary>
    private static List<Point> LongestPart(IReadOnlyList<Point> points, PlateSpan span)
    {
        var parts = new List<List<Point>>();
        var current = new List<Point>();
        for (var i = 0; i < points.Count; i++)
        {
            var point = points[i];
            var isIn = span.Contains(point.X);
            if (i > 0)
            {
                var previous = points[i - 1];
                var wasIn = span.Contains(previous.X);
                if (wasIn && !isIn)
                {
                    current.Add(AtX(previous, point, point.X < span.From ? span.From : span.To));
                    parts.Add(current);
                    current = [];
                }
                else if (!wasIn && isIn)
                {
                    current.Add(AtX(previous, point, previous.X < span.From ? span.From : span.To));
                }
                else if (!wasIn && !isIn && Math.Sign(previous.X - span.From) != Math.Sign(point.X - span.From))
                {
                    // Crosses the whole span between two points.
                    var (first, second) = previous.X < point.X ? (span.From, span.To) : (span.To, span.From);
                    parts.Add([AtX(previous, point, first), AtX(previous, point, second)]);
                }
            }
            if (isIn) current.Add(point);
        }
        parts.Add(current);
        return parts.MaxBy(p => p.Count < 2 ? 0 : new Polyline(p, isClosed: false).Length) ?? [];
    }

    /// <summary>
    /// The points without those that repeat the one before (and, for a closed polygon, the last that repeats the first). Cutting
    /// at a corner gives the same point twice, and a plate edge on the profile's edge leaves only points on that edge, which
    /// can't be drawn: a path has no steps without length.
    /// </summary>
    private static List<Point> WithoutRepeats(List<Point> points, bool isClosed)
    {
        var result = new List<Point>(points.Count);
        foreach (var point in points)
            if (result.Count == 0 || !point.IsCloseTo(result[^1])) result.Add(point);
        if (isClosed) while (result.Count > 1 && result[^1].IsCloseTo(result[0])) result.RemoveAt(result.Count - 1);
        return result;
    }

    private static Point AtX(Point a, Point b, double x) =>
        Math.Abs(b.X - a.X) < Tolerance.Length ? new(x, a.Y) : Point.Lerp(a, b, (x - a.X) / (b.X - a.X));
}
