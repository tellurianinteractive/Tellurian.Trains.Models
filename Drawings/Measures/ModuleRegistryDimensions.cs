using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Models.Drawings;

/// <summary>Whether a module's shape can be given by the Module Registry's few dimensions.</summary>
public enum ModuleShape
{
    /// <summary>The drawing doesn't tell the shape for sure, such as when it has no main path and its end plates allow several.</summary>
    Unknown,
    /// <summary>A straight, a curve of one radius turning one way, or both: the dimensions describe it.</summary>
    Regular,
    /// <summary>Any other shape, such as one with more than two end plates: only the drawing describes it.</summary>
    Irregular,
}

/// <summary>
/// The dimensions of a module as the Module Registry keeps them, from its drawing: a straight, a radius with an angle, a length
/// and a width, in millimetres and degrees. Only a <see cref="ModuleShape.Regular"/> module has other dimensions than the length.
/// </summary>
/// <remarks>
/// The number of end plates decides, not of end profiles: a plate can have several. Unlike <see cref="ModuleMeasures"/>, which
/// sums what the main path has, these are given only when they describe the module.
/// </remarks>
public sealed record ModuleRegistryDimensions
{
    /// <summary>Whether the dimensions describe the module.</summary>
    public required ModuleShape Shape { get; init; }

    /// <summary>
    /// The length of the main path, or else of the longest way along the drawn tracks (<see cref="ModuleTrackPath.LongestLength"/>);
    /// null when the drawing has neither.
    /// </summary>
    public double? Length { get; init; }

    /// <summary>The length of the straight part, 0 for only a curve.</summary>
    public double? Straight { get; init; }

    /// <summary>The radius of the curve; null without one.</summary>
    public double? Radius { get; init; }

    /// <summary>The angle of the curve; null without one.</summary>
    public double? Angle { get; init; }

    /// <summary>The widest part; null also when the outline can't be told, as when a side doesn't meet its end plate.</summary>
    public double? Width { get; init; }

    private const int MaxEndPlates = 2;

    /// <summary>The dimensions of the module drawn in <paramref name="drawing"/>.</summary>
    /// <exception cref="KeyNotFoundException">The end profile of an exit that isn't on a drawn plate isn't available.</exception>
    public static ModuleRegistryDimensions From(ModuleDrawing drawing, Func<Guid, EndProfile?> endProfiles)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        ArgumentNullException.ThrowIfNull(endProfiles);
        var plates = ModuleMainPath.PlatePoses(drawing).Count;
        var length = drawing.MainPath?.ToPath().Length ?? ModuleTrackPath.LongestLength(drawing, endProfiles);
        if (plates > MaxEndPlates) return new() { Shape = ModuleShape.Irregular, Length = length };
        if (ModuleMainPath.Of(drawing) is not { } main) return new() { Shape = plates == 1 ? ModuleShape.Irregular : ModuleShape.Unknown, Length = length };
        if (!IsStraightAndCurve(main)) return new() { Shape = ModuleShape.Irregular, Length = main.Length };
        var arcs = main.Segments.OfType<ArcSegment>().ToList();
        return new()
        {
            Shape = ModuleShape.Regular,
            Length = main.Length,
            Straight = main.Segments.OfType<LineSegment>().Sum(l => l.Length),
            Radius = arcs.Count == 0 ? null : arcs[0].Radius,
            Angle = arcs.Count == 0 ? null : arcs.Sum(a => Math.Abs(a.SweepDegrees)),
            Width = ModuleMeasurement.Width(main, drawing, endProfiles),
        };
    }

    /// <summary>Whether the path has no corners, and its curves have one radius and turn one way.</summary>
    private static bool IsStraightAndCurve(SegmentPath path)
    {
        var arcs = path.Segments.OfType<ArcSegment>().ToList();
        if (arcs.Any(a => Math.Abs(a.Radius - arcs[0].Radius) > Tolerance.Written || Math.Sign(a.SweepDegrees) != Math.Sign(arcs[0].SweepDegrees))) return false;
        var parts = path.Segments.Where(s => s.HasLength).ToList();
        return parts.Zip(parts.Skip(1)).All(joint => Math.Abs((joint.Second.StartPose.Heading - joint.First.EndPose.Heading).Signed.Degrees) <= ModuleMainPath.StraightAngle);
    }
}
