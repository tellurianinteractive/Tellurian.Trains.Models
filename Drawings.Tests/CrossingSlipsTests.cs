namespace Tellurian.Trains.Models.Drawings.Tests;

/// <summary>
/// The slips of a crossing of two tracks drawn as lines: which obtuse angles they are in, the bars that show them, and how
/// they are written to a module file.
/// </summary>
[TestClass]
public sealed class CrossingSlipsTests
{
    // A horizontal track and a diagonal rising at 40° crossing it at the origin.
    private static readonly ModuleDrawing Crossing = new()
    {
        TrackElements =
        [
            new FlexTrack { Id = 1, Path = PathDrawing.Polyline([new Point(-500, 0), new Point(500, 0)]) },
            new FlexTrack { Id = 2, Path = PathDrawing.Polyline([Point.Origin + Vector.FromAngle(new Angle(220), 400), Point.Origin + Vector.FromAngle(new Angle(40), 400)]) },
        ],
    };

    [TestMethod]
    public void TheObtuseAnglesAreOppositeEachOther()
    {
        var angles = CrossingSlips.ObtuseAngles(Angle.Zero, new Angle(40)).Select(a => a.Degrees).Order().ToArray();

        Assert.AreEqual(110, angles[0], Precision);
        Assert.AreEqual(290, angles[1], Precision);
    }

    [TestMethod]
    public void ASingleSlipHasABarBesideTheHorizontalTrackInItsObtuseAngle()
    {
        var slips = new CrossingSlips { At = Point.Origin, Toward = 110 };

        var (start, end) = slips.Bars(Crossing).Single();

        // Up and to the left, as in the symbol: beside the track going left, in the angle between it and the diagonal going up.
        var middle = Point.Lerp(start, end, 0.5);
        Assert.AreEqual(-CrossingSlips.BarOffset, middle.X, Precision);
        Assert.AreEqual(CrossingSlips.BarDistance, middle.Y, Precision);
        Assert.AreEqual(0, end.Y - start.Y, Precision, "parallel to the horizontal track");
        Assert.AreEqual(CrossingSlips.BarLength, start.DistanceTo(end), Precision);
    }

    [TestMethod]
    public void TheDirectionNeedNotBeExact()
    {
        var slips = new CrossingSlips { At = Point.Origin, Toward = 300 };

        var middle = slips.Bars(Crossing).Select(b => Point.Lerp(b.Start, b.End, 0.5)).Single();

        Assert.AreEqual(CrossingSlips.BarOffset, middle.X, Precision);
        Assert.AreEqual(-CrossingSlips.BarDistance, middle.Y, Precision);
    }

    [TestMethod]
    public void ADoubleSlipHasABarInEachObtuseAngle()
    {
        var slips = new CrossingSlips { At = Point.Origin, Toward = 110, IsDouble = true };

        var middles = slips.Bars(Crossing).Select(b => Point.Lerp(b.Start, b.End, 0.5)).OrderBy(p => p.X).ToList();

        Assert.HasCount(2, middles);
        Assert.IsTrue(middles[0].IsCloseTo(new Point(-CrossingSlips.BarOffset, CrossingSlips.BarDistance), Precision));
        Assert.IsTrue(middles[1].IsCloseTo(new Point(CrossingSlips.BarOffset, -CrossingSlips.BarDistance), Precision));
    }

    [TestMethod]
    public void WhereNoTracksCrossThereAreNoBars()
    {
        var slips = new CrossingSlips { At = new Point(300, 200), Toward = 110 };

        Assert.IsEmpty(slips.Bars(Crossing));
    }

    [TestMethod]
    public void SlipsAreWrittenAndReadInTheirOwnList()
    {
        var drawing = Crossing.With(d => d.CrossingSlips = [new CrossingSlips { At = Point.Origin, Toward = 110, IsDouble = true }]);
        var content = new ModuleFileContent { Module = new Module { Name = "Crossing", Drawing = drawing } };

        var json = DrawingFileSerializer.Serialize(content);
        var read = DrawingFileSerializer.DeserializeModule(json).Module.Drawing.CrossingSlips.Single();

        StringAssert.Contains(json, "\"crossingSlips\"");
        Assert.IsTrue(read.At.IsCloseTo(Point.Origin, Precision));
        Assert.AreEqual(110, read.Toward, Precision);
        Assert.IsTrue(read.IsDouble);
    }
}
