using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Models.Drawings;

/// <summary>What is wrong with a point of a module's track plan (<see cref="TrackPlanCheck"/>).</summary>
public enum TrackPlanProblemCode
{
    /// <summary>Three tracks meet, but not as a turnout: no one of them leads in with the other two leading out.</summary>
    NotATurnout,

    /// <summary>Four or more track directions meet at one point.</summary>
    TooManyTracksMeet,

    /// <summary>
    /// A track ends at an end plate, but not at one of its end profile's track positions. A track for a future extension
    /// (<see cref="TrackElement.IsFutureExtension"/>) may.
    /// </summary>
    TrackOffEndProfile,

    /// <summary>A track of an end profile has no drawn track joined to it.</summary>
    EndProfileTrackNotJoined,

    /// <summary>A line of a track starts and ends at the same point: two of the track's points are in the same place.</summary>
    LineWithoutLength,
}

/// <summary>A problem of a module's track plan, and where it is.</summary>
public sealed record TrackPlanProblem(TrackPlanProblemCode Code, Point At);

/// <summary>
/// Checks a module's track plan (spec MD-6, MD-7): where tracks meet, three as a turnout, one leading in and two out, and
/// not four or more; and at the end plates, every track on one of the end profile's track positions, within the joint
/// tolerance, and every end profile track with a track joined to it. A track's lines must also have a length.
/// </summary>
public static class TrackPlanCheck
{
    /// <summary>
    /// Two directions are counted as the same way when they are less than this many degrees apart: the two outgoing tracks
    /// of a turnout both go on from the track coming in. No turnout branches off more steeply, and a limit well below a
    /// right angle keeps a branch drawn at a right angle, a hair off on screen, from passing as a turnout.
    /// </summary>
    public const double SameWay = 60;

    /// <summary>The problems of <paramref name="drawing"/>'s track plan, with <paramref name="tolerance"/> mm at the end plates.</summary>
    public static IReadOnlyList<TrackPlanProblem> Problems(ModuleDrawing drawing, Func<Guid, EndProfile?> endProfiles, double tolerance)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        ArgumentNullException.ThrowIfNull(endProfiles);
        var network = new TrackNetwork(drawing);
        var problems = new List<TrackPlanProblem>();

        var checkedPoints = new List<Point>();
        foreach (var end in network.Lines.SelectMany(l => l.Ends))
        {
            if (checkedPoints.Any(p => p.IsCloseTo(end, TrackNetwork.JoinTolerance))) continue;
            checkedPoints.Add(end);
            var directions = Directions(network, end);
            if (directions.Count >= 4 && !IsSlip(drawing, end, directions)) problems.Add(new(TrackPlanProblemCode.TooManyTracksMeet, end));
            else if (directions.Count == 3 && !IsTurnout(directions)) problems.Add(new(TrackPlanProblemCode.NotATurnout, end));
        }

        var positions = drawing.Exits
            .SelectMany(e => e.EndProfileFrom(endProfiles) is { } profile ? ModuleGeometry.TrackPositions(e, profile) : [])
            .Select(p => p.Position)
            .ToList();
        var extensionEnds = ModuleGeometry.FutureExtensionEnds(drawing);
        foreach (var end in network.Lines.SelectMany(l => l.Ends).Where(e => TrackNetwork.ExitAt(e, drawing, endProfiles) is { EndProfile: not null }))
        {
            if (extensionEnds.Exists(x => x.IsCloseTo(end, TrackNetwork.JoinTolerance))) continue;
            if (!positions.Any(p => p.IsCloseTo(end, tolerance)) && !problems.Any(p => p.Code == TrackPlanProblemCode.TrackOffEndProfile && p.At.IsCloseTo(end, TrackNetwork.JoinTolerance)))
                problems.Add(new(TrackPlanProblemCode.TrackOffEndProfile, end));
        }
        problems.AddRange(ModuleGeometry.OpenTrackPositions(drawing, endProfiles)
            .Select(p => new TrackPlanProblem(TrackPlanProblemCode.EndProfileTrackNotJoined, p.Position)));
        problems.AddRange(network.Lines.SelectMany(l => l.Path.Segments).Where(s => !s.HasLength)
            .Select(s => new TrackPlanProblem(TrackPlanProblemCode.LineWithoutLength, s.Start)));
        return problems;
    }

    /// <summary>
    /// The directions tracks leave <paramref name="point"/> in: one along a track that ends there, two along a track it lies
    /// on between its ends.
    /// </summary>
    private static List<Vector> Directions(TrackNetwork network, Point point)
    {
        var directions = new List<Vector>();
        foreach (var line in network.Lines.Where(l => l.Passes(point)))
        {
            var path = line.Path;
            if (path.Start.IsCloseTo(point, TrackNetwork.JoinTolerance)) directions.Add(path.StartPose.Forward);
            else if (path.End.IsCloseTo(point, TrackNetwork.JoinTolerance)) directions.Add(-path.EndPose.Forward);
            else
            {
                var forward = path.Project(point).Pose.Forward;
                directions.Add(forward);
                directions.Add(-forward);
            }
        }
        return directions;
    }

    /// <summary>
    /// Whether four directions at <paramref name="point"/> are a single or double slip that tracks were split at: two tracks
    /// going straight through it, marked with slips (<see cref="ModuleDrawing.CrossingSlips"/>). A flat crossing is two
    /// tracks that both go on there.
    /// </summary>
    private static bool IsSlip(ModuleDrawing drawing, Point point, IReadOnlyList<Vector> directions)
    {
        if (directions.Count != 4 || !drawing.CrossingSlips.Any(s => s.At.IsCloseTo(point, TrackNetwork.JoinTolerance))) return false;
        var limit = -Math.Cos(StraightOn * Math.PI / 180);
        bool IsStraightOn(int a, int b) => directions[a].Normalized.Dot(directions[b].Normalized) < limit;
        return Enumerable.Range(1, 3).Count(j => IsStraightOn(0, j)) == 1
            && Enumerable.Range(1, 3).Where(j => !IsStraightOn(0, j)).ToList() is [var b, var c] && IsStraightOn(b, c);
    }

    /// <summary>Two directions at a slip are one track through it when they are this many degrees from opposite, or closer.</summary>
    private const double StraightOn = 1;

    /// <summary>Whether three directions are a turnout: one of them, turned round, goes the same way as both the others.</summary>
    private static bool IsTurnout(IReadOnlyList<Vector> directions)
    {
        var limit = Math.Cos(SameWay * Math.PI / 180);
        for (var i = 0; i < 3; i++)
        {
            var coming = -directions[i];
            if (Enumerable.Range(0, 3).Where(j => j != i).All(j => coming.Dot(directions[j]) > limit)) return true;
        }
        return false;
    }
}
