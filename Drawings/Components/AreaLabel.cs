using System.Runtime.CompilerServices;
using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Models.Drawings.Components;

/// <summary>
/// The text of an area, such as a no-go zone or a reserved area, written as large as fits inside it: along the longer side of a
/// rectangle; in an area of another shape, such as an L, in the largest box for the text that lies wholly inside it, upright or
/// along one of its longer sides. It is never larger than fits, so that it never reaches outside the area.
/// </summary>
/// <param name="Center">The centre of the text.</param>
/// <param name="Size">The text height, mm.</param>
/// <param name="Rotation">The direction the text is written in.</param>
/// <param name="HasSubtitle">Whether there is a smaller line under the text, such as the area's size, so that <see cref="Center"/> is the middle of both.</param>
public readonly record struct AreaLabel(Point Center, double Size, Angle Rotation, bool HasSubtitle = false)
{
    /// <summary>The height of the line under the text relative to the text's.</summary>
    public const double SubtitlePerTitle = 0.6;

    /// <summary>The space between the text and the line under it relative to the text's height.</summary>
    public const double LineGap = 0.2;

    /// <summary>How much shorter each step is when the text's place is moved to where it can be larger.</summary>
    private const double Shorter = 0.7;

    /// <summary>The height of the line under the text, mm.</summary>
    public double SubtitleSize => Size * SubtitlePerTitle;

    /// <summary>The centre of the text.</summary>
    public Point Title => HasSubtitle ? Center + Up * (Size * (LineGap + SubtitlePerTitle) / 2) : Center;

    /// <summary>The centre of the line under the text.</summary>
    public Point Subtitle => Center - Up * (Size * (1 + LineGap) / 2);

    private Vector Up => Vector.FromAngle(Rotation + Angle.Quarter);

    /// <summary>The width of a character relative to the text height, a little more than the average, so that a text rather fits.</summary>
    public const double CharacterWidth = 0.62;

    /// <summary>The part of the area's height that the text may take.</summary>
    public const double HeightShare = 0.5;

    /// <summary>The part of the area's length that the text may take.</summary>
    public const double LengthShare = 0.85;

    /// <summary>How many places across and along an area of another shape than a rectangle the text is tried at.</summary>
    private const int Places = 24;

    /// <summary>How many times the size of the text in such a place is halved towards the largest that fits.</summary>
    private const int Steps = 16;

    /// <summary>How many of an area's longest sides the text is tried along, besides upright.</summary>
    private const int Directions = 2;

    /// <summary>What is worked out for an area, which only changes when the area is changed, as on a drag.</summary>
    private static readonly ConditionalWeakTable<PathDrawing, Dictionary<string, AreaLabel>> Known = [];

    /// <summary>Where and how large <paramref name="text"/> is written in <paramref name="area"/>, with <paramref name="subtitle"/> smaller under it.</summary>
    public static AreaLabel Fit(PathDrawing area, string text, string? subtitle = null)
    {
        ArgumentNullException.ThrowIfNull(area);
        ArgumentNullException.ThrowIfNull(text);
        var known = Known.GetOrCreateValue(area);
        var key = $"{text}\n{subtitle}";
        lock (known)
        {
            if (known.TryGetValue(key, out var label)) return label;
            return known[key] = Work(area, text, subtitle);
        }
    }

    private static AreaLabel Work(PathDrawing area, string text, string? subtitle)
    {
        // The box the text takes, by its height: as long as the longer line over the share of the length it may take, and as high as both lines over their share of the height.
        var characters = Math.Max(Math.Max(1, text.Length), (subtitle?.Length ?? 0) * SubtitlePerTitle);
        var lines = subtitle is null ? 1 : 1 + LineGap + SubtitlePerTitle;
        var (along, across) = (characters * CharacterWidth / LengthShare, lines / HeightShare);
        var hasSubtitle = subtitle is not null;
        if (area.TryGetRectangle(out var center, out var width, out var depth, out var turn))
        {
            var (length, height, rotation) = width >= depth ? (width, depth, turn) : (depth, width, turn + Angle.Quarter);
            return new(center, Math.Min(height / across, length / along), rotation.Signed, hasSubtitle);
        }
        var outline = area.Tessellate(Tolerance.AreaChord);
        if (outline.Points.Count < 3) return new(outline.Bounds.Center, 0, Angle.Zero, hasSubtitle);
        var directions = outline.Edges().OrderByDescending(e => e.Start.DistanceTo(e.End)).Take(Directions)
            .Select(e => Upright((e.End - e.Start).Direction)).Prepend(Angle.Zero).Distinct().ToList();
        return directions.Select(d => Inside(outline, d, along, across, hasSubtitle)).MaxBy(l => l.Size);
    }

    /// <summary>The largest text box in <paramref name="outline"/> written in <paramref name="direction"/>: the best of places across it, then moved to where it can be larger.</summary>
    private static AreaLabel Inside(Polyline outline, Angle direction, double along, double across, bool hasSubtitle)
    {
        // In coordinates where the text runs along X.
        var turned = new Polyline(outline.Points.Select(p => Point.Origin + p.AsVector.Rotated(-direction)), isClosed: true);
        var bounds = turned.Bounds;
        var largest = Math.Min(bounds.Width / along, bounds.Height / across);
        double Largest(Point middle, double atLeast)
        {
            if (!turned.Contains(middle) || !Fits(turned, middle, atLeast, along, across)) return 0;
            var (low, high) = (atLeast, largest);
            for (var step = 0; step < Steps; step++)
            {
                var size = (low + high) / 2;
                if (Fits(turned, middle, size, along, across)) low = size; else high = size;
            }
            return low;
        }
        var (best, bestSize) = (bounds.Center, 0.0);
        for (var i = 0; i < Places; i++)
            for (var j = 0; j < Places; j++)
            {
                var middle = new Point(bounds.Min.X + bounds.Width * (i + 0.5) / Places, bounds.Min.Y + bounds.Height * (j + 0.5) / Places);
                if (Largest(middle, bestSize) is var size && size > bestSize) (best, bestSize) = (middle, size);
            }
        // Then nudged from the best of those places, in ever shorter steps, to where the text can be larger still.
        var (stepX, stepY) = (bounds.Width / Places / 2, bounds.Height / Places / 2);
        for (var round = 0; round < Steps && bestSize > 0; round++)
        {
            foreach (var move in new[] { new Vector(stepX, 0), new Vector(-stepX, 0), new Vector(0, stepY), new Vector(0, -stepY) })
                if (Largest(best + move, bestSize) is var size && size > bestSize) (best, bestSize) = (best + move, size);
            (stepX, stepY) = (stepX * Shorter, stepY * Shorter);
        }
        return new(Point.Origin + best.AsVector.Rotated(direction), bestSize, direction, hasSubtitle);
    }

    /// <summary>Whether a text of <paramref name="size"/> centred at <paramref name="middle"/> lies wholly inside <paramref name="outline"/>.</summary>
    private static bool Fits(Polyline outline, Point middle, double size, double along, double across)
    {
        var half = new Vector(along * size / 2, across * size / 2);
        Point[] corners = [new(middle.X - half.X, middle.Y - half.Y), new(middle.X + half.X, middle.Y - half.Y), new(middle.X + half.X, middle.Y + half.Y), new(middle.X - half.X, middle.Y + half.Y)];
        if (!corners.All(outline.Contains)) return false;
        for (var k = 0; k < corners.Length; k++)
        {
            var (a, b) = (corners[k], corners[(k + 1) % corners.Length]);
            foreach (var (c, d) in outline.Edges())
                if (Measure.SegmentIntersection(a, b, c, d) is { } crossing && !crossing.IsCloseTo(a) && !crossing.IsCloseTo(b) && !IsOn(crossing, c, d)) return false;
        }
        return true;
    }

    /// <summary>Whether <paramref name="point"/> is an end of the edge from <paramref name="c"/> to <paramref name="d"/>, where an edge touching a corner of the box is still outside it.</summary>
    private static bool IsOn(Point point, Point c, Point d) => point.IsCloseTo(c) || point.IsCloseTo(d);

    /// <summary>The direction turned so that a text written in it is upright.</summary>
    private static Angle Upright(Angle direction)
    {
        var degrees = direction.Signed.Degrees;
        return new(degrees > 90 ? degrees - 180 : degrees <= -90 ? degrees + 180 : degrees);
    }
}
