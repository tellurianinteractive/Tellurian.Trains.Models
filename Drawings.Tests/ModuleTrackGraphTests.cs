using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Models.Drawings.Tests;

[TestClass]
public sealed class ModuleTrackGraphTests
{
    private const double Length = 1000;
    private const double PlateWidth = 500;

    private static readonly ModuleEndPlate West = new() { Id = 1, Pose = new(Point.Origin, Angle.Half), Width = PlateWidth };
    private static readonly ModuleEndPlate East = new() { Id = 2, Pose = new(new(Length, 0), Angle.Zero), Width = PlateWidth };

    private static FlexTrack Track(int? stationTrack, params Point[] points) =>
        new() { Path = PathDrawing.Polyline(points), StationTrackId = stationTrack };

    private static ModuleDrawing Drawing(params TrackElement[] tracks) => new() { EndPlates = [West, East], TrackElements = [.. tracks] };

    private static ModuleRoute? Route(ModuleDrawing drawing, ModuleRouteEnd from, ModuleRouteEnd to) => new ModuleTrackGraph(drawing).Route(from, to);

    [TestMethod]
    public void TheShortestRouteBetweenTheEndPlatesIsTaken()
    {
        var drawing = Drawing(Track(1, new(0, 0), new(Length, 0)), Track(2, new(300, 0), new(500, 100), new(Length, 100)));
        var route = Route(drawing, ModuleRouteEnd.Plate(West), ModuleRouteEnd.Plate(East))!;
        Assert.AreEqual(Length, route.Length, TestTolerance.Precision);
        CollectionAssert.AreEqual(new[] { 1 }, route.TrackIds.ToArray());
    }

    [TestMethod]
    public void ARouteGoesOnAtABranchBetweenTheTrackPoints()
    {
        var drawing = Drawing(Track(1, new(0, 0), new(600, 0)), Track(2, new(300, 0), new(500, 100), new(Length, 100)));
        var route = Route(drawing, ModuleRouteEnd.Plate(West), ModuleRouteEnd.Plate(East))!;
        Assert.AreEqual(300 + Math.Sqrt(200 * 200 + 100 * 100) + 500, route.Length, TestTolerance.Precision);
        CollectionAssert.AreEqual(new[] { 1, 2 }, route.TrackIds.ToArray());
    }

    [TestMethod]
    public void ARouteNeverTurnsBackWhereTracksJoin()
    {
        // From the west plate to a dead end; the track that leads east starts from a branch pointing back west.
        var drawing = Drawing(Track(1, new(0, 0), new(500, 0)), Track(2, new(300, 0), new(100, 100)), Track(3, new(100, 100), new(Length, 100)));
        Assert.IsNull(Route(drawing, ModuleRouteEnd.Plate(West), ModuleRouteEnd.Plate(East)));
        Assert.IsNull(Route(drawing, ModuleRouteEnd.Plate(West), ModuleRouteEnd.Track(2)), "Track 2 is reached only by reversing.");
        Assert.IsNotNull(Route(drawing, ModuleRouteEnd.Track(2), ModuleRouteEnd.Track(1)), "From track 2 onto track 1 is no turn back.");
    }

    [TestMethod]
    public void ARouteTakesNoSharpTurnWhereTracksJoin()
    {
        var drawing = Drawing(Track(1, new(0, 0), new(300, 0)), Track(2, new(300, 0), new(400, 173), new(Length, 173)));
        Assert.IsNull(Route(drawing, ModuleRouteEnd.Plate(West), ModuleRouteEnd.Plate(East)), "A turn of 60° is no turnout.");
    }

    [TestMethod]
    public void AStationTrackCanBeReachedFromAnEndPlate()
    {
        var drawing = Drawing(Track(1, new(0, 0), new(Length, 0)), Track(2, new(300, 0), new(500, 100), new(800, 100)));
        var route = Route(drawing, ModuleRouteEnd.Plate(East), ModuleRouteEnd.Track(2));
        Assert.IsNull(route, "From the east, the branch to track 2 points back.");
        Assert.IsNotNull(Route(drawing, ModuleRouteEnd.Plate(West), ModuleRouteEnd.Track(2)));
    }

    [TestMethod]
    public void WithoutAMainPathTheModuleIsMeasuredAlongTheTracks()
    {
        var drawing = Drawing(Track(1, new(0, 0), new(300, 0), new(Length, 100)));
        var expected = 300 + Math.Sqrt(700 * 700 + 100 * 100);
        Assert.AreEqual(expected, ModuleTrackPath.Of(drawing)!.Length, TestTolerance.Precision);
        Assert.AreEqual(expected, ModuleMeasurement.Derive(drawing, _ => null).Length!.Value, TestTolerance.Precision);
    }

    [TestMethod]
    public void TheMainPathIsMeasuredWhenThereIsOne()
    {
        var drawing = Drawing(Track(1, new(0, 0), new(300, 0), new(Length, 100)));
        drawing.MainPath = PathDrawing.Polyline([new(0, 0), new(Length, 0)]);
        Assert.AreEqual(Length, ModuleTrackPath.Of(drawing)!.Length, TestTolerance.Precision);
    }

    [TestMethod]
    public void AModuleWithoutTwoEndPlatesHasNoPathAlongItsTracks()
    {
        var drawing = Drawing(Track(1, new(0, 0), new(Length, 0)));
        drawing.EndPlates = [West];
        Assert.IsNull(ModuleTrackPath.Of(drawing));
    }
}
