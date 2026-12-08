using System.Globalization;

namespace Tellurian.Trains.Models.Drawings.Components;

/// <summary>
/// The measures of a module, drawn in its plan view (Schedules <c>ModelSurfaceAnalysis.md</c> 4.3): the overall
/// length and depth of its baseboard as dimension lines below and beside it, and, for a curved module, its radius and
/// angle as a note under the track, opposite the module's name (<see cref="ModuleNameLabel.PlaceUnder"/>). What is measured comes from the shared model (<c>ModuleMeasurement</c>).
/// </summary>
public static class ModuleDimensions
{
    /// <param name="drawing">The module's drawing.</param>
    /// <param name="measures">The module's measures, from the shared model; null leaves out the radius and angle.</param>
    /// <param name="gap">The distance between the baseboard and its dimension lines, mm.</param>
    /// <param name="textSize">The height of the curve note, mm.</param>
    /// <param name="trackHalfWidth">Half the width of a track, e.g. half the sleeper length, mm, to keep the curve note off the track.</param>
    public static ModuleDimensionSet Create(ModuleDrawing drawing, ModuleMeasures? measures, double gap, double textSize = 0, double trackHalfWidth = 0)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        var box = Baseboard(drawing);
        if (box.IsEmpty) return new([], null, null);
        Point lowerLeft = box.Min, lowerRight = new(box.Max.X, box.Min.Y), upperRight = box.Max;
        List<Dimension> lines =
        [
            Dimension.Place(lowerLeft, lowerRight, new(box.Min.X, box.Min.Y - gap), DimensionKind.Horizontal),
            Dimension.Place(lowerRight, upperRight, new(box.Max.X + gap, box.Min.Y), DimensionKind.Vertical),
        ];
        var curve = measures is { Radius: double radius, Angle: double angle } && radius > 0
            ? string.Create(CultureInfo.InvariantCulture, $"R {Math.Round(radius):0} · {Math.Round(angle, 1):0.#}°")
            : null;
        if (curve is null) return new(lines, null, null);
        var note = ModuleNameLabel.PlaceUnder(drawing, Angle.Zero, trackHalfWidth, textSize, curve.Length * ModuleNameLabel.CharacterWidthPerSize * textSize);
        return new(lines, curve, note.At) { CurveTextRotation = note.Rotation };
    }

    /// <summary>The extent of the module's baseboard: its sections and sides, else its track.</summary>
    public static BoundingBox Baseboard(ModuleDrawing drawing)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        var box = BoundingBox.Empty;
        foreach (var path in drawing.Sections.Select(s => s.Outline).Concat(drawing.Sides.Select(s => s.Path)))
            box = box.Union(path.ToPath().Bounds);
        if (box.IsEmpty)
            foreach (var track in drawing.TrackElements) box = Bounds(track).Union(box);
        return box;
    }

    /// <summary>The extent of a track element: its routes, or a turntable's rim.</summary>
    internal static BoundingBox Bounds(TrackElement track) =>
        track is Turntable turntable ? turntable.Bounds : track.Routes().Aggregate(BoundingBox.Empty, (b, r) => b.Union(r.Bounds));
}

/// <summary>What <see cref="ModuleDimensions"/> draws: dimension lines, and a note of the curve where it goes.</summary>
/// <param name="Lines">The dimension lines.</param>
/// <param name="CurveText">The radius and angle of a curved module, e.g. "R 2000 · 30°"; null for a straight one.</param>
/// <param name="CurveTextAt">Where the centre of the curve note goes: under the track, opposite the module's name.</param>
public sealed record ModuleDimensionSet(IReadOnlyList<Dimension> Lines, string? CurveText, Point? CurveTextAt)
{
    /// <summary>The direction the curve note reads in: the same as the module's name.</summary>
    public Angle CurveTextRotation { get; init; }

    /// <summary>The extent of the dimension lines, for fitting the view around them.</summary>
    public BoundingBox Bounds => Lines.SelectMany(d => { var (s, e) = d.Line(); return new[] { s, e, d.Start, d.End }; })
        .Aggregate(BoundingBox.Empty, (box, point) => box.Including(point));
}
