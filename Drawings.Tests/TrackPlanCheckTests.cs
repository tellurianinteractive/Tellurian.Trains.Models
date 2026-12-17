namespace Tellurian.Trains.Models.Drawings.Tests;

/// <summary>
/// Checks of a module's track plan (spec MD-6, MD-7) on the sample module, 1200 mm long with two through tracks: where
/// tracks meet, and at the end plates.
/// </summary>
[TestClass]
public sealed class TrackPlanCheckTests
{
    private const double Tolerance = 0.5;
    private static readonly Catalogue Catalogue = SampleCatalogue.Instance;

    private static ModuleDrawing Straight() => TestModules.SampleStraight().Drawing;

    /// <summary>The upper through track's Y and its west end's X.</summary>
    private static (double Y, double X0) Upper(ModuleDrawing drawing)
    {
        var routes = drawing.TrackElements.Select(t => t.Routes()[0]).ToList();
        var upper = routes.MaxBy(r => r.Start.Y)!;
        return (upper.Start.Y, Math.Min(upper.Start.X, upper.End.X));
    }

    private static ModuleDrawing With(ModuleDrawing drawing, params Point[][] tracks) =>
        drawing.With(d => d.TrackElements = [.. d.TrackElements, .. tracks.Select(points => (TrackElement)new FlexTrack { Path = PathDrawing.Polyline(points) })]);

    private static IReadOnlyList<TrackPlanProblem> Problems(ModuleDrawing drawing) => TrackPlanCheck.Problems(drawing, Catalogue.FindEndProfile, Tolerance);

    [TestMethod]
    public void ThroughTracksHaveNoProblems() => Assert.IsEmpty(Problems(Straight()));

    // A siding leaving the upper track 300 mm along, at a slant, ending free: a turnout, one track in and two out.
    [TestMethod]
    public void SidingBranchingAtASlantIsATurnout()
    {
        var drawing = Straight();
        var (y, x0) = Upper(drawing);
        Assert.IsEmpty(Problems(With(drawing, [new Point(x0 + 300, y), new Point(x0 + 400, y + 60), new Point(x0 + 900, y + 60)])));
    }

    [TestMethod]
    public void BranchAtARightAngleIsNotATurnout()
    {
        var drawing = Straight();
        var (y, x0) = Upper(drawing);
        var problem = Problems(With(drawing, [new Point(x0 + 300, y), new Point(x0 + 300, y + 200)])).Single();
        Assert.AreEqual(TrackPlanProblemCode.NotATurnout, problem.Code);
        Assert.AreEqual(x0 + 300, problem.At.X, Precision);
    }

    [TestMethod]
    public void FourTracksMeetingAtOnePointAreTooMany()
    {
        var drawing = Straight();
        var (y, x0) = Upper(drawing);
        var problems = Problems(With(drawing, [new Point(x0 + 300, y), new Point(x0 + 400, y + 60)], [new Point(x0 + 300, y), new Point(x0 + 400, y + 120)]));
        Assert.AreEqual(TrackPlanProblemCode.TooManyTracksMeet, problems.Single().Code);
    }

    // A diagonal split in two where it crosses the upper through track: four track ends meet there. As a slip, they are two
    // tracks going through it; as a flat crossing, too many tracks meet.
    [TestMethod]
    public void ATrackSplitAtASlipIsTwoTracksThroughIt()
    {
        var drawing = Straight();
        var (y, x0) = Upper(drawing);
        var at = new Point(x0 + 500, y);
        var split = With(drawing, [at - new Vector(100, 60), at], [at, at + new Vector(100, 60)]);
        Assert.AreEqual(TrackPlanProblemCode.TooManyTracksMeet, Problems(split).Single().Code);

        var slip = split.With(d => d.CrossingSlips = [new CrossingSlips { At = at, Toward = 90 }]);
        Assert.IsEmpty(Problems(slip));
        var bent = With(drawing, [at - new Vector(100, 60), at], [at, at + new Vector(100, 20)]).With(d => d.CrossingSlips = slip.CrossingSlips);
        Assert.AreEqual(TrackPlanProblemCode.TooManyTracksMeet, Problems(bent).Single().Code, "Not straight on through the slip.");
    }

    // A track ending on the west end plate 100 mm along it from the end profile's centre, where there is no track position.
    [TestMethod]
    public void TrackEndingOffTheEndProfilesTracksIsReported()
    {
        var drawing = Straight();
        var exit = drawing.Exits.OrderBy(e => e.Pose.Position.X).First();
        var start = exit.Pose.Position + exit.Pose.Left * 100;
        var problem = Problems(With(drawing, [start, start - exit.Pose.Forward * 200])).Single();
        Assert.AreEqual(TrackPlanProblemCode.TrackOffEndProfile, problem.Code);
    }

    // The same track, marked as a future extension: it needs no end profile, and its end isn't one to be continued.
    [TestMethod]
    public void TrackForAFutureExtensionMayEndOffTheEndProfilesTracks()
    {
        var drawing = Straight();
        var exit = drawing.Exits.OrderBy(e => e.Pose.Position.X).First();
        var start = exit.Pose.Position + exit.Pose.Left * 100;
        var extension = new FlexTrack { Path = PathDrawing.Polyline([start, start - exit.Pose.Forward * 200]), IsFutureExtension = true };
        var marked = drawing.With(d => d.TrackElements = [.. d.TrackElements, extension]);

        Assert.DoesNotContain(p => p.Code == TrackPlanProblemCode.TrackOffEndProfile, Problems(marked));
        Assert.DoesNotContain(e => e.IsCloseTo(start), ModuleGeometry.FreeTrackEnds(marked, Catalogue.FindEndProfile));
    }

    [TestMethod]
    public void EndProfileTrackWithoutATrackIsReported()
    {
        var drawing = Straight();
        drawing = drawing.With(d => d.TrackElements = [.. d.TrackElements.Skip(1)]);
        var problems = Problems(drawing);
        Assert.HasCount(2, problems, "Both ends of the missing through track.");
        Assert.IsTrue(problems.All(p => p.Code == TrackPlanProblemCode.EndProfileTrackNotJoined));
    }
}
