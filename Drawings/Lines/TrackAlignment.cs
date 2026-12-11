using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Models.Drawings;

/// <summary>
/// How the tracks of two module ends line up where they are joined, worked out when the ends can't be compared by their end
/// profiles because one or both has none (<see cref="ModuleExit.EndProfile"/>), such as at an internal end plate
/// (<see cref="ModuleEndPlate.IsInternal"/>). An end with an end profile has its tracks; one without has the tracks drawn
/// to its end plate, at the angles they are drawn. The tracks line up when both ends have as many, each meets one of the
/// other's at the same place within the joint tolerance and runs on at the same angle: a double track keeps its distance
/// c/c, and a single track meets the other end's track. Shown purple in a layout drawing.
/// </summary>
/// <param name="IsAligned">Whether the tracks line up.</param>
/// <param name="TracksAtFirst">The number of tracks at the first end.</param>
/// <param name="TracksAtSecond">The number of tracks at the second end.</param>
/// <param name="LargestOffset">The largest distance between two tracks that meet, mm; 0 when the counts differ or there are none.</param>
/// <param name="LargestAngle">The largest difference in angle between two tracks that meet, degrees; 0 when the counts differ or there are none.</param>
public sealed record TrackAlignment(bool IsAligned, int TracksAtFirst, int TracksAtSecond, double LargestOffset, double LargestAngle)
{
    /// <summary>
    /// Two tracks that meet run on at the same angle when they differ by no more than this, degrees: at an oblique joint
    /// a larger kink would be seen, and felt by a train.
    /// </summary>
    public const double AngleTolerance = 1.0;

    /// <summary>
    /// How the tracks at <paramref name="first"/> and <paramref name="second"/> line up when the two exits are joined face
    /// to face, each with its end profile (null when it has none or it isn't available).
    /// </summary>
    /// <param name="first">The first exit and its drawing.</param>
    /// <param name="firstProfile">The end profile of the first exit; null to use the tracks drawn to its plate.</param>
    /// <param name="second">The second exit and its drawing.</param>
    /// <param name="secondProfile">The end profile of the second exit; null to use the tracks drawn to its plate.</param>
    /// <param name="tolerance">How far apart two tracks may meet, mm.</param>
    public static TrackAlignment Of((ModuleDrawing Drawing, ModuleExit Exit) first, EndProfile? firstProfile, (ModuleDrawing Drawing, ModuleExit Exit) second, EndProfile? secondProfile, double tolerance)
    {
        var a = TracksAt(first.Drawing, first.Exit, firstProfile);
        // Face to face, the second end's left is the first end's right: its offsets change sign, its angles don't.
        var b = TracksAt(second.Drawing, second.Exit, secondProfile).Select(t => new EndTrack(-t.Offset, t.Angle)).ToList();
        if (a.Count != b.Count || a.Count == 0) return new(false, a.Count, b.Count, 0, 0);
        double largestOffset = 0, largestAngle = 0;
        var unmatched = new List<EndTrack>(b);
        var isAligned = true;
        foreach (var track in a)
        {
            var nearest = unmatched.MinBy(o => Math.Abs(o.Offset - track.Offset));
            unmatched.Remove(nearest);
            var offset = Math.Abs(nearest.Offset - track.Offset);
            var angle = Math.Abs((nearest.Angle - track.Angle).Signed.Degrees);
            largestOffset = Math.Max(largestOffset, offset);
            largestAngle = Math.Max(largestAngle, angle);
            if (offset > tolerance || angle > AngleTolerance) isAligned = false;
        }
        return new(isAligned, a.Count, b.Count, largestOffset, largestAngle);
    }

    /// <summary>
    /// The tracks at <paramref name="exit"/>, in its end view X (positive towards the right as seen from outside) with the
    /// angle each runs out of the module at, from the exit's heading: those of <paramref name="profile"/>, square to the
    /// plate, or without one, the tracks drawn to the exit's end plate, leaving out buffer stops and tracks for a future
    /// extension.
    /// </summary>
    public static IReadOnlyList<EndTrack> TracksAt(ModuleDrawing drawing, ModuleExit exit, EndProfile? profile)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        ArgumentNullException.ThrowIfNull(exit);
        if (profile is not null) return [.. profile.Oriented(exit.Orientation).Tracks.Select(t => new EndTrack(t.Offset, Angle.Zero)).OrderBy(t => t.Offset)];
        var (centre, halfWidth) = exit.PlateId is { } id && drawing.EndPlate(id) is { } plate ? (plate.Pose.Position, plate.Width / 2) : (exit.Pose.Position, double.PositiveInfinity);
        var tracks = new List<EndTrack>();
        foreach (var point in drawing.TrackElements.Where(e => e is not BufferStop && !e.IsFutureExtension).SelectMany(e => e.ConnectionPoints()))
        {
            var fromCentre = point.Position - centre;
            if (Math.Abs(fromCentre.Dot(exit.Pose.Forward)) > TrackNetwork.JoinTolerance || Math.Abs(fromCentre.Dot(exit.Pose.Left)) > halfWidth + TrackNetwork.JoinTolerance) continue;
            if (point.Forward.Dot(exit.Pose.Forward) <= 0) continue;
            var offset = (point.Position - exit.Pose.Position).Dot(exit.Pose.Left);
            if (tracks.Exists(t => Math.Abs(t.Offset - offset) <= TrackNetwork.JoinTolerance)) continue;
            tracks.Add(new(offset, (point.Heading - exit.Pose.Heading).Signed));
        }
        return [.. tracks.OrderBy(t => t.Offset)];
    }
}

/// <summary>A track at a module end: where it is in the end's end view X, mm, and the angle it runs out at from the end's heading.</summary>
public readonly record struct EndTrack(double Offset, Angle Angle);
