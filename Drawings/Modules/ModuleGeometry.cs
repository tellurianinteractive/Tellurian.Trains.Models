using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Models.Drawings;

/// <summary>
/// Plan-view geometry of a module drawing that depends on the exits' end profiles:
/// end plates, track positions at exits and the assembled outline.
/// </summary>
public static class ModuleGeometry
{
    /// <summary>How far apart a side's end and its end-plate corner may be, mm (NF-8).</summary>
    public const double CornerTolerance = 0.01;

    /// <summary>
    /// The plan position of a point at <paramref name="endViewX"/> on the exit's end view X axis.
    /// Seen from outside, the end view's right is the exit's left-hand side in plan.
    /// </summary>
    public static Point ToPlan(ModuleExit exit, double endViewX) => exit.Pose.Position + exit.Pose.Left * endViewX;

    /// <summary>The plate of an exit that isn't on a drawn plate: <paramref name="plateWidth"/> mm wide and centred on the exit.</summary>
    public static EndPlate EndPlate(ModuleExit exit, double plateWidth) => new(null, exit.Pose, plateWidth, [exit]);

    /// <summary>The plate of an exit that isn't on a drawn plate, as wide as the plate of <paramref name="profile"/>.</summary>
    public static EndPlate EndPlate(ModuleExit exit, EndProfile profile) =>
        EndPlate(exit, EndProfileAnalysis.PlateWidth(profile));

    /// <summary>A drawn end plate with the exits of <paramref name="drawing"/> on it.</summary>
    public static EndPlate EndPlate(ModuleDrawing drawing, ModuleEndPlate plate)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        ArgumentNullException.ThrowIfNull(plate);
        return new(plate.Id, plate.Pose, plate.Width, drawing.ExitsOn(plate.Id));
    }

    /// <summary>
    /// The track centre positions where tracks cross the exit's end plate, from the end profile as built
    /// at the exit (its orientation), with the exit's heading.
    /// </summary>
    public static IReadOnlyList<Pose> TrackPositions(ModuleExit exit, EndProfile profile) =>
        [.. profile.Oriented(exit.Orientation).Tracks
            .OrderBy(t => t.Offset)
            .Select(t => new Pose(ToPlan(exit, t.Offset), exit.Pose.Heading))];

    /// <summary>
    /// The track positions of the drawing's end profiles (<see cref="TrackPositions"/>) that no drawn track starts or ends at:
    /// where the tracks drawn inside the module are to be joined to the end profiles, e.g. on a station drawn without through
    /// tracks. Exits whose end profile isn't available have none.
    /// </summary>
    public static IReadOnlyList<Pose> OpenTrackPositions(ModuleDrawing drawing, Func<Guid, EndProfile?> endProfiles)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        ArgumentNullException.ThrowIfNull(endProfiles);
        var ends = drawing.TrackElements.SelectMany(t => t.Routes()).SelectMany(r => new[] { r.Start, r.End }).ToList();
        return [.. drawing.Exits
            .SelectMany(e => e.EndProfileFrom(endProfiles) is { } profile ? TrackPositions(e, profile) : [])
            .Where(p => !ends.Any(end => end.IsCloseTo(p.Position, TrackNetwork.JoinTolerance)))];
    }

    /// <summary>
    /// The ends of the drawing's tracks that join no other track and aren't at an exit: where tracks are to be continued,
    /// e.g. the inner end of the straight track from an end plate on a station drawn without through tracks. An end at
    /// another track's end, or lying on another track between its ends (a branch), at a buffer stop, on a turntable's
    /// rim, or of a track for a future extension isn't free.
    /// </summary>
    public static IReadOnlyList<Point> FreeTrackEnds(ModuleDrawing drawing, Func<Guid, EndProfile?> endProfiles)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        ArgumentNullException.ThrowIfNull(endProfiles);
        var network = new TrackNetwork(drawing);
        var stops = drawing.TrackElements.OfType<BufferStop>().Select(b => b.Pose.Position).ToList();
        var turntables = drawing.TrackElements.OfType<Turntable>().ToList();
        var extensions = FutureExtensionEnds(drawing);
        return [.. network.Lines
            .SelectMany(line => line.Ends.Select(end => (Line: line, End: end)))
            .Where(x => !network.LinesJoinedAt(x.End, x.Line).Any())
            .Select(x => x.End)
            .Where(end => !stops.Any(stop => stop.IsCloseTo(end, TrackNetwork.JoinTolerance)))
            .Where(end => !turntables.Exists(turntable => turntable.IsOnRim(end, TrackNetwork.JoinTolerance)))
            .Where(end => !TrackNetwork.IsAtExit(end, drawing, endProfiles))
            .Where(end => !extensions.Exists(x => x.IsCloseTo(end, TrackNetwork.JoinTolerance)))];
    }

    /// <summary>
    /// The ends at <paramref name="plates"/> of tracks that aren't joined to other modules there
    /// (<see cref="TrackElement.IsFutureExtension"/>), heading out of the module: where a drawing marks them.
    /// </summary>
    public static IReadOnlyList<Pose> EndsNotJoined(ModuleDrawing drawing, IReadOnlyList<EndPlate> plates)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        ArgumentNullException.ThrowIfNull(plates);
        return [.. FutureExtensionEnds(drawing)
            .Select(end => plates.FirstOrDefault(p => Measure.PointToSegment(end, p.LeftCorner, p.RightCorner) <= TrackNetwork.JoinTolerance) is { } plate ? new Pose(end, plate.Pose.Heading) : default(Pose?))
            .OfType<Pose>()];
    }

    /// <summary>The ends of the routes of the drawing's tracks for a future extension (<see cref="TrackElement.IsFutureExtension"/>).</summary>
    internal static List<Point> FutureExtensionEnds(ModuleDrawing drawing) =>
        [.. drawing.TrackElements.Where(t => t.IsFutureExtension).SelectMany(t => t.Routes()).SelectMany(r => new[] { r.Start, r.End })];

    /// <summary>
    /// The outline of the drawing: the end plates and the sides between them, counter-clockwise.
    /// Null when the drawing has no sides.
    /// </summary>
    /// <exception cref="InvalidOperationException">A side refers to an unknown plate or exit, or doesn't meet its end-plate corners.</exception>
    /// <exception cref="KeyNotFoundException">The end profile of an exit that isn't on a drawn plate isn't available.</exception>
    public static SegmentPath? Outline(ModuleDrawing drawing, Func<Guid, EndProfile?> endProfiles)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        if (drawing.Sides.Count == 0) return null;
        var plates = Plates(drawing, endProfiles);
        var sides = drawing.Sides.Select(s => s.Path.ToPath()).ToList();
        var segments = new List<Segment>();
        for (var i = 0; i < drawing.Sides.Count; i++)
        {
            var side = drawing.Sides[i];
            var from = PlateAt(drawing, plates, side.FromPlate, side.FromExit);
            var to = PlateAt(drawing, plates, side.ToPlate, side.ToExit);
            CheckCorner(sides[i].Start, from.RightCorner, $"Side {i} doesn't start at the right corner of {Name(side.FromPlate, side.FromExit)}.");
            CheckCorner(sides[i].End, to.LeftCorner, $"Side {i} doesn't end at the left corner of {Name(side.ToPlate, side.ToExit)}.");

            var previousEnd = sides[(i + sides.Count - 1) % sides.Count].End;
            segments.Add(new LineSegment(previousEnd, sides[i].Start));
            segments.AddRange(sides[i].Segments);
        }
        return new SegmentPath(segments, isClosed: true);
    }

    /// <summary>
    /// Where a line of a side starts and ends at the same point, as two corners of the outline are in the same place. A side
    /// of one line only isn't counted: its ends are the corners of end plates, which may meet.
    /// </summary>
    public static IReadOnlyList<Point> OutlineLinesWithoutLength(ModuleDrawing drawing)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        return [.. drawing.Sides.Where(s => s.Path.Steps.Count > 1).SelectMany(s => s.Path.ToPath().Segments).Where(s => !s.HasLength).Select(s => s.Start)];
    }

    /// <summary>
    /// The end plates of the drawing: the drawn plates, in their order, with the exits on them, and then a plate of its own
    /// for each exit that isn't on a drawn plate, as wide as its end profile.
    /// </summary>
    /// <exception cref="KeyNotFoundException">The end profile of an exit that isn't on a drawn plate isn't available.</exception>
    public static IReadOnlyList<EndPlate> Plates(ModuleDrawing drawing, Func<Guid, EndProfile?> endProfiles)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        ArgumentNullException.ThrowIfNull(endProfiles);
        return [.. drawing.EndPlates.Select(p => EndPlate(drawing, p)),
            .. drawing.Exits.Where(e => !IsOnDrawnPlate(drawing, e) && e.EndProfile is not null).Select(e =>
                EndPlate(e, e.EndProfileFrom(endProfiles) ?? throw new KeyNotFoundException($"End profile {e.EndProfile!.Name} ({e.EndProfile.Id}) of exit {e.Label} isn't available.")))];
    }

    /// <summary>
    /// The end plates of the drawing that can be laid out without the end profiles that aren't available: as
    /// <see cref="Plates"/>, leaving out the plates of exits whose end profile is missing.
    /// </summary>
    public static IReadOnlyList<EndPlate> AvailablePlates(ModuleDrawing drawing, Func<Guid, EndProfile?>? endProfiles)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        return [.. drawing.EndPlates.Select(p => EndPlate(drawing, p)),
            .. drawing.Exits.Where(e => !IsOnDrawnPlate(drawing, e)).Select(e => endProfiles is not null && e.EndProfileFrom(endProfiles) is { } profile ? EndPlate(e, profile) : null).OfType<EndPlate>()];
    }

    /// <summary>
    /// Where a module is joined at <paramref name="exit"/>: the middle of its tracks on the joint face, heading out of the module. Two
    /// modules meet with their tracks in line, wherever the tracks are on the end plates, which can then be offset sideways: a track isn't
    /// always in the middle of its end profile. The tracks are those of the end profile, as built at the exit, or without one
    /// those drawn to the end plate. The exit's own pose when there are none.
    /// </summary>
    public static Pose JoinPose(ModuleDrawing drawing, ModuleExit exit, Func<Guid, EndProfile?> endProfiles)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        ArgumentNullException.ThrowIfNull(exit);
        ArgumentNullException.ThrowIfNull(endProfiles);
        var offsets = exit.EndProfileFrom(endProfiles) is { } profile
            ? [.. profile.Tracks.Select(t => exit.Orientation == ProfileOrientation.Mirrored ? -t.Offset : t.Offset)]
            : TrackAlignment.TracksAt(drawing, exit, profile: null).Select(t => t.Offset).ToList();
        return offsets.Count == 0 ? exit.Pose : exit.Pose with { Position = exit.Pose.Position + exit.Pose.Left * ((offsets.Min() + offsets.Max()) / 2) };
    }

    /// <summary>
    /// The part of the exit's end profile that is on its drawn end plate, in the end view X of the profile as built at the
    /// exit; null when the exit has a plate of its own, which has all of the profile.
    /// </summary>
    public static PlateSpan? PlateSpan(ModuleDrawing drawing, ModuleExit exit)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        ArgumentNullException.ThrowIfNull(exit);
        return exit.PlateId is { } id && drawing.EndPlate(id) is { } plate ? EndPlate(drawing, plate).SpanAt(exit) : null;
    }

    /// <summary>
    /// The tracks of the exit's end profile, as built at the exit, whose track bed isn't all on its drawn end plate
    /// (ModuleDrawing §10); none when the exit has a plate of its own.
    /// </summary>
    public static IReadOnlyList<EndProfileTrack> TracksBeyondPlate(ModuleDrawing drawing, ModuleExit exit, EndProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        if (PlateSpan(drawing, exit) is not { } span) return [];
        var oriented = profile.Oriented(exit.Orientation);
        return [.. oriented.Tracks.Where(t => oriented.TrackBounds(t) is var box && !(span.Contains(box.Min.X) && span.Contains(box.Max.X)))];
    }

    private static bool IsOnDrawnPlate(ModuleDrawing drawing, ModuleExit exit) => exit.PlateId is { } id && drawing.EndPlate(id) is not null;

    private static EndPlate PlateAt(ModuleDrawing drawing, IReadOnlyList<EndPlate> plates, int? plateId, ExitPlace? exitPlace)
    {
        if (plateId is { } id) return plates.FirstOrDefault(p => p.Id == id) ?? throw new InvalidOperationException($"A side refers to the end plate {id}, which the module doesn't have.");
        if (exitPlace is null) throw new InvalidOperationException("A side refers to neither an end plate nor an exit.");
        var exit = drawing.Exit(exitPlace) ?? throw new InvalidOperationException($"A side refers to the exit {exitPlace}, which the module doesn't have.");
        return plates.First(p => p.Exits.Contains(exit));
    }

    private static string Name(int? plateId, ExitPlace? exitPlace) => plateId is { } id ? $"end plate {id}" : $"exit {exitPlace}";

    private static void CheckCorner(Point actual, Point expected, string message)
    {
        if (!actual.IsCloseTo(expected, CornerTolerance)) throw new InvalidOperationException($"{message} Gap {actual.DistanceTo(expected):0.###} mm.");
    }
}
