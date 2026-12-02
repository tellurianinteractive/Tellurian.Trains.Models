namespace Tellurian.Trains.Models.Drawings.Tests;

/// <summary>
/// Tracks drawn as polylines that start or end on another track between its points, as a siding branching off the main
/// track (spec MD-6): joined there, so not a stub at that end, not a free end, and reaching the exits through the track it
/// branches off. The sample module is 1200 mm long with two through tracks; the sidings branch off the upper one.
/// </summary>
[TestClass]
public sealed class TrackBranchTests
{
    private const int MainTrackId = 1;
    private const int SidingId = 9;
    private const double Offset = 60;

    private static readonly Catalogue Catalogue = SampleCatalogue.Instance;

    private static (ModuleDrawing Drawing, double Y) Module(params Point[][] sidings)
    {
        var drawing = TestModules.SampleStraight().Drawing;
        var main = drawing.TrackElements.OrderByDescending(t => t.Routes()[0].Start.Y).First();
        var y = main.Routes()[0].Start.Y;
        var x0 = drawing.TrackElements.Min(t => Math.Min(t.Routes()[0].Start.X, t.Routes()[0].End.X));
        var elements = drawing.TrackElements.Select(t => ReferenceEquals(t, main) ? t.With(e => e.StationTrackId = MainTrackId) : t).ToList();
        elements.AddRange(sidings.Select(points => new FlexTrack { Path = PathDrawing.Polyline(points.Select(p => new Point(x0 + p.X, y + p.Y))), StationTrackId = SidingId }));
        return (drawing.With(d => d.TrackElements = elements), y);
    }

    /// <summary>A siding from 300 mm along the main track, out to 60 mm beside it, ending free at 900 mm.</summary>
    private static readonly Point[] Stub = [new(300, 0), new(400, Offset), new(900, Offset)];

    /// <summary>A loop from 300 mm along the main track back onto it at 1000 mm.</summary>
    private static readonly Point[] Loop = [new(300, 0), new(400, Offset), new(900, Offset), new(1000, 0)];

    [TestMethod]
    public void BranchStartingBetweenThePointsOfAnotherTrackIsNoFreeEnd()
    {
        var (drawing, y) = Module(Stub);

        var free = ModuleGeometry.FreeTrackEnds(drawing, Catalogue.FindEndProfile);

        Assert.HasCount(1, free, "Only the far end of the siding.");
        Assert.AreEqual(y + Offset, free[0].Y, Precision);
    }

    [TestMethod]
    public void SidingEndingFreeIsAStubAndALoopIsNot()
    {
        Assert.IsTrue(StationTrackMeasurement.IsStub(Module(Stub).Drawing, SidingId, Catalogue.FindEndProfile));
        Assert.IsFalse(StationTrackMeasurement.IsStub(Module(Loop).Drawing, SidingId, Catalogue.FindEndProfile), "Both ends are on the main track.");
        Assert.IsFalse(StationTrackMeasurement.IsStub(Module(Loop).Drawing, MainTrackId, Catalogue.FindEndProfile));
    }

    [TestMethod]
    public void LoopHasNoFreeEnds() => Assert.IsEmpty(ModuleGeometry.FreeTrackEnds(Module(Loop).Drawing, Catalogue.FindEndProfile));

    // The siding's length is where trains on it clear the main track by the fouling distance: along its straight part, and
    // the part of its diagonals beyond that distance.
    [TestMethod]
    public void SidingLengthEndsWhereItClearsTheMainTrack()
    {
        var length = StationTrackMeasurement.UsableLength(Module(Loop).Drawing, SidingId, foulingDistance: 45);

        Assert.IsGreaterThan(500.0, length, "The straight part, 500 mm, and some of the diagonals.");
        Assert.IsLessThan(500 + 2 * Math.Sqrt(100 * 100 + Offset * Offset), length, "Not the part of the diagonals near the main track.");
    }

    [TestMethod]
    public void TwoTracksCrossingWithoutEndsThereAreNotJoined()
    {
        var (drawing, _) = Module([new Point(500, 200), new Point(500, -200)]);
        Assert.HasCount(2, ModuleGeometry.FreeTrackEnds(drawing, Catalogue.FindEndProfile), "Both ends of the crossing line are free.");
    }
}
