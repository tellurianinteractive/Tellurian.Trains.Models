using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Models.Drawings.Tests;

/// <summary>
/// The distance of a stretch where the locations are drawn without a main path, as stations usually are: along the drawn
/// tracks, from halfway through each location.
/// </summary>
[TestClass]
public sealed class StretchDistanceAlongTracksTests
{
    private const double Millimetre = 0.001;
    private const int LeftPlate = 1;
    private const int RightPlate = 2;
    private const int UpPlate = 3;

    [TestMethod]
    public void StationsWithoutMainPathAreMeasuredAlongTheirTracks()
    {
        var layout = new LayoutDrawingContent();
        var a = layout.Place(Drawn("Aby", 2000, isStation: true));
        var p = layout.Place(Drawn("p", 1000, isStation: false));
        var b = layout.Place(Drawn("Bby", 4000, isStation: true));
        layout.Add(new Line { Entries = [Entry(a), Entry(p), Entry(b)] });

        var stretch = layout.ToLayout().TrackStretches.Single();

        Assert.AreEqual(1 + 1 + 2, stretch.Distance, Precision);
    }

    [TestMethod]
    public void ATerminusIsMeasuredToTheMiddleOfItsLongestTrack()
    {
        var layout = new LayoutDrawingContent();
        var a = layout.Place(Drawn("Aby", 2000, isStation: true));
        var terminus = Drawn("Bby", 3000, isStation: true);
        terminus.Drawing.EndPlates.RemoveAll(p => p.Id == RightPlate);
        terminus.Drawing.Exits.RemoveAll(e => e.PlateId == RightPlate);
        var b = layout.Place(terminus);
        layout.Add(new Line { Entries = [Entry(a), Entry(b)] });

        Assert.AreEqual(1 + 1.5, layout.ToLayout().TrackStretches.Single().Distance, Precision);
    }

    [TestMethod]
    public void ABranchIsMeasuredAlongTheTrackItLeavesBy()
    {
        var layout = new LayoutDrawingContent();
        var junction = Drawn("Jby", 2000, isStation: true);
        // Branches off at 500 mm and leaves upwards at 30°, 1000 mm on; the shortest way through is to the left plate.
        var end = new Pose(new Point(500, 0), new Angle(30)).Advanced(1000);
        junction.Drawing.TrackElements.Add(new FlexTrack { Path = PathDrawing.Polyline([new(500, 0), end.Position]) });
        junction.Drawing.EndPlates.Add(new() { Id = UpPlate, Pose = end, Width = 100 });
        junction.Drawing.Exits.Add(new() { Label = "U", Direction = ExitSide.Up, PlateId = UpPlate, Pose = end });
        var j = layout.Place(junction);
        var b = layout.Place(Drawn("Bby", 2000, isStation: true));
        layout.Add(new Line { Entries = [Entry(j)] });
        layout.Add(new Line { StartAt = new(j.Id, ExitSide.Up), Entries = [Entry(b)] });

        Assert.AreEqual(0.75 + 1, layout.ToLayout().TrackStretches.Single().Distance, Millimetre);
    }

    private static LineEntry Entry(PlacedModule module) => new() { ModuleId = module.Id };

    /// <summary>A straight module with one track along X, an end plate at each end, and no main path.</summary>
    private static Module Drawn(string name, double length, bool isStation)
    {
        var module = new Module { Id = Guid.NewGuid(), Name = name, OperationLocation = isStation ? new Station(0, name, name[..3]) : null };
        var drawing = module.Drawing;
        drawing.TrackElements.Add(new FlexTrack { Path = PathDrawing.Polyline([new(0, 0), new(length, 0)]) });
        var (left, right) = (new Pose(new(0, 0), Angle.Half), new Pose(new(length, 0), Angle.Zero));
        drawing.EndPlates.Add(new() { Id = LeftPlate, Pose = left, Width = 100 });
        drawing.EndPlates.Add(new() { Id = RightPlate, Pose = right, Width = 100 });
        drawing.Exits.Add(new() { Label = "L", Direction = ExitSide.Left, PlateId = LeftPlate, Pose = left });
        drawing.Exits.Add(new() { Label = "R", Direction = ExitSide.Right, PlateId = RightPlate, Pose = right });
        return module;
    }
}
