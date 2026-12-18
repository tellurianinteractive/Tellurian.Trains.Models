using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Models.Drawings.Components;

/// <summary>
/// The measures of an area, such as a no-go zone or a reserved area, drawn outside it: the width and depth of a rectangle, or the
/// length of each straight side of another shape. Arcs aren't measured.
/// </summary>
public static class AreaDimensions
{
    /// <summary>The size of <paramref name="area"/> in square metres; none for an area that isn't closed.</summary>
    public static double SquareMetres(PathDrawing area)
    {
        ArgumentNullException.ThrowIfNull(area);
        return area.IsClosed ? Math.Abs(area.Tessellate(Tolerance.AreaChord).SignedArea) / SquareMillimetresPerSquareMetre : 0;
    }

    /// <summary>The size of <paramref name="area"/> as written under its text, to a tenth: "12.5 m²", "24 m²".</summary>
    public static string SquareMetresText(PathDrawing area) => $"{NumberInput.Format(SquareMetres(area), 1, System.Globalization.CultureInfo.CurrentCulture)} m²";

    private const double SquareMillimetresPerSquareMetre = 1_000_000;

    /// <summary>The dimensions of <paramref name="area"/>, <paramref name="offset"/> mm outside its sides; none for an area that isn't closed.</summary>
    public static IReadOnlyList<Dimension> Of(PathDrawing area, double offset)
    {
        ArgumentNullException.ThrowIfNull(area);
        if (!area.IsClosed) return [];
        var path = area.ToPath();
        var lines = path.Segments.OfType<LineSegment>().Where(s => s.Length > Tolerance.Length).ToList();
        if (lines.Count == 0) return [];
        // Dimensions are drawn to the left of the direction from start to end: outside a clockwise area, inside a counter-clockwise one.
        var outside = path.Tessellate(Tolerance.AreaChord).IsCounterClockwise ? -offset : offset;
        var measured = area.TryGetRectangle(out _, out _, out _, out _) ? lines.Take(2) : lines;
        return [.. measured.Select(l => new Dimension { Start = l.Start, End = l.End, Kind = DimensionKind.Aligned, Offset = outside })];
    }
}
