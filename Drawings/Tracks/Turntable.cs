using System.Text.Json.Serialization;
using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Models.Drawings;

/// <summary>
/// A turntable: a round pit of <see cref="Diameter"/> round <see cref="Center"/>, drawn as a circle. Tracks end on its
/// rim, at right angles to it, where the bridge can meet them: anywhere round it, or at its <see cref="TrackAngles"/>
/// when it has fixed places for tracks. It has no routes of its own, since the bridge turns.
/// </summary>
public sealed class Turntable : TrackElement
{
    /// <summary>The middle of the turntable, module coordinates.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public required Point Center { get; set; }

    /// <summary>The diameter of the pit, mm: about the length of the bridge.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public required double Diameter { get; set; }

    /// <summary>
    /// The directions from the centre where tracks meet the rim, degrees counter-clockwise from the module's x axis, as
    /// headings are; null when tracks may meet it anywhere. Some turntables have tracks only at fixed angles.
    /// </summary>
    public List<double>? TrackAngles { get; set; }

    /// <summary>The rim, as a closed path.</summary>
    [JsonIgnore]
    public PathDrawing Rim => PathDrawing.Circle(Center, Diameter);

    /// <summary>The square that holds the turntable.</summary>
    [JsonIgnore]
    public BoundingBox Bounds => new(Center - new Vector(Diameter / 2, Diameter / 2), Center + new Vector(Diameter / 2, Diameter / 2));

    /// <summary>Whether <paramref name="point"/> is on the rim, within <paramref name="tolerance"/> mm: where a track ends on it.</summary>
    public bool IsOnRim(Point point, double tolerance) => Math.Abs(point.DistanceTo(Center) - (Diameter / 2)) <= tolerance;

    /// <summary>The direction from the centre to <paramref name="point"/>, degrees from 0 to 360.</summary>
    public double AngleOf(Point point) => (point - Center).Direction.Normalized.Degrees;

    /// <summary>The point on the rim in the direction <paramref name="angle"/>, degrees, from the centre.</summary>
    public Point RimPoint(double angle) => Center + Vector.FromAngle(new Angle(angle), Diameter / 2);

    /// <summary>
    /// Where a track that comes from <paramref name="from"/> outside the rim meets it: at the nearest of the
    /// <see cref="TrackAngles"/>, or, without them, where the line from <paramref name="from"/> to the centre crosses the
    /// rim, so that the track meets it at right angles.
    /// </summary>
    public Point TrackEnd(Point from)
    {
        var angle = AngleOf(from);
        if (TrackAngles is not { Count: > 0 } angles) return RimPoint(angle);
        return RimPoint(angles.MinBy(a => Apart(a, angle)));
    }

    /// <summary>How far apart two directions are round the circle, degrees from 0 to 180.</summary>
    private static double Apart(double a, double b)
    {
        var difference = (new Angle(a) - new Angle(b)).Normalized.Degrees;
        return difference > 180 ? 360 - difference : difference;
    }

    /// <inheritdoc/>
    public override IReadOnlyList<SegmentPath> Routes() => [];

    /// <inheritdoc/>
    public override IReadOnlyList<Pose> ConnectionPoints() => [];
}
