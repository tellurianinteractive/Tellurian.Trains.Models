using System.Text.Json.Serialization;
using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Models.Drawings;

/// <summary>
/// The slips of a crossing where two tracks drawn as lines cross, both going on (spec MD-6): a single slip has one, in one
/// of the two obtuse angles between the tracks, where a train can turn from one track to the other; a double slip has one
/// in each. A crossing without slips is a flat crossing, and has none (<see cref="ModuleDrawing.CrossingSlips"/>). The
/// tracks stay as drawn: the slips only say which way trains can turn, shown as a short bar in each obtuse angle with a
/// slip (<see cref="Bars"/>).
/// </summary>
public sealed record CrossingSlips : ExtensibleRecord
{
    /// <summary>The length of a bar, mm.</summary>
    public const double BarLength = 30;

    /// <summary>How far from the crossing a bar's middle is along the track it lies beside, mm.</summary>
    public const double BarOffset = 25;

    /// <summary>How far a bar is from the track it lies beside, mm.</summary>
    public const double BarDistance = 8;

    /// <summary>Two directions of tracks through the crossing are the same track within this angle, degrees.</summary>
    private const double SameTrackAngle = 1;

    /// <summary>Where the tracks cross, in module coordinates.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public required Point At { get; init; }

    /// <summary>
    /// The direction from <see cref="At"/> into the obtuse angle of a single slip, degrees counter-clockwise from the X axis;
    /// for a double slip, into one of its two angles. It needn't be exact: the obtuse angle nearest to it is meant.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public required double Toward { get; init; }

    /// <summary>A double slip, with slips in both obtuse angles; otherwise a single slip.</summary>
    public bool IsDouble { get; init; }

    /// <summary>
    /// The directions into the two obtuse angles between tracks crossing in the directions <paramref name="first"/> and
    /// <paramref name="second"/>, opposite each other: where slips run. With tracks at right angles, two opposite right angles.
    /// </summary>
    public static IReadOnlyList<Angle> ObtuseAngles(Angle first, Angle second) =>
        [.. Obtuse(first, second).Select(a => new Angle(a.From + a.Size / 2).Normalized)];

    /// <summary>
    /// The bars that show the slips in <paramref name="drawing"/>: in each obtuse angle with a slip, a bar parallel to the
    /// one of the angle's two tracks that is nearer to horizontal, beside it. None when two tracks don't cross at <see cref="At"/>.
    /// </summary>
    public IReadOnlyList<(Point Start, Point End)> Bars(ModuleDrawing drawing)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        var directions = new List<Angle>();
        foreach (var line in new TrackNetwork(drawing).Lines.Where(l => l.Passes(At)))
        {
            var heading = line.Path.Project(At).Pose.Heading;
            if (directions.TrueForAll(d => Axis(d, heading) > SameTrackAngle)) directions.Add(heading);
        }
        if (directions.Count < 2) return [];
        var angles = Obtuse(directions[0], directions[1]);
        var toward = new Angle(Toward);
        var chosen = IsDouble ? angles : [angles.MinBy(a => Math.Abs(Signed(new Angle(a.From + a.Size / 2) - toward)))];
        return [.. chosen.Select(Bar)];
    }

    /// <summary>The bar in an obtuse angle, beside the track nearer to horizontal, on the inside of the angle.</summary>
    private (Point Start, Point End) Bar((double From, double Size) angle)
    {
        var (first, last) = (new Angle(angle.From), new Angle(angle.From + angle.Size));
        var isFirst = Math.Abs(Math.Sin(first.Radians)) <= Math.Abs(Math.Sin(last.Radians));
        var along = Vector.FromAngle(isFirst ? first : last);
        // The angle goes counter-clockwise from its first track to its last, so its inside is to the left of the first.
        var inside = isFirst ? along.LeftNormal : -along.LeftNormal;
        var middle = At + along * BarOffset + inside * BarDistance;
        return (middle - along * (BarLength / 2), middle + along * (BarLength / 2));
    }

    /// <summary>The two obtuse angles between the tracks, each as where it starts and how wide it is, counter-clockwise, degrees.</summary>
    private static List<(double From, double Size)> Obtuse(Angle first, Angle second)
    {
        var arms = new[] { first, first + Angle.Half, second, second + Angle.Half }.Select(a => a.Normalized.Degrees).Order().ToList();
        var angles = Enumerable.Range(0, arms.Count)
            .Select(i => (From: arms[i], Size: ((arms[(i + 1) % arms.Count] - arms[i]) % 360 + 360) % 360))
            .ToList();
        var widest = angles.IndexOf(angles.MaxBy(a => a.Size));
        return [angles[widest], angles[(widest + 2) % arms.Count]];
    }

    /// <summary>How far apart two directions are as lines, ignoring which way along them: 0–90 degrees.</summary>
    private static double Axis(Angle a, Angle b)
    {
        var difference = Math.Abs((a - b).Normalized.Degrees) % 180;
        return difference > 90 ? 180 - difference : difference;
    }

    private static double Signed(Angle angle) => angle.Signed.Degrees;
}
