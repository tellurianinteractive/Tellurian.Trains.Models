namespace Tellurian.Trains.Models.Drawings.Geometry.Tests;

/// <summary>An open polyline offset sideways, e.g. a track parallel to another at a centre distance.</summary>
[TestClass]
public sealed class PolylineOffsetTests
{
    private static Polyline Open(params Point[] points) => new(points, isClosed: false);

    [TestMethod]
    public void StraightLineMovesSideways()
    {
        var offset = Open(new(0, 0), new(1000, 0)).Offset(45);
        CollectionAssert.AreEqual(new[] { new Point(0, 45), new Point(1000, 45) }, offset.Points.ToArray(), "Positive is to the left.");
    }

    [TestMethod]
    public void NegativeDistanceIsToTheRight() =>
        Assert.AreEqual(new Point(0, -45), Open(new(0, 0), new(1000, 0)).Offset(-45).Points[0]);

    // A bend of a right angle: the parallel line keeps 45 mm from both lines, its corner where the moved lines meet.
    [TestMethod]
    public void BendKeepsTheDistanceFromBothLines()
    {
        var offset = Open(new(0, 0), new(500, 0), new(500, 500)).Offset(45);

        Assert.AreEqual(new Point(455, 45), offset.Points[1]);
        Assert.AreEqual(45, Measure.PointToSegment(offset.Points[1], new(0, 0), new(500, 0)), Precision);
        Assert.AreEqual(45, Measure.PointToSegment(offset.Points[1], new(500, 0), new(500, 500)), Precision);
    }

    // On the outside of a bend the corner lies beyond the ends of the lines' segments, so its distance is to the lines
    // through them.
    [TestMethod]
    public void ShallowBendKeepsTheDistanceFromBothLines()
    {
        var line = Open(new(0, 0), new(400, 0), new(800, 100));
        var offset = line.Offset(-45);

        Assert.AreEqual(45, LineDistance(offset.Points[1], new(0, 0), new(400, 0)), Precision);
        Assert.AreEqual(45, LineDistance(offset.Points[1], new(400, 0), new(800, 100)), Precision);
        Assert.AreEqual(45, LineDistance(offset.Points[2], new(400, 0), new(800, 100)), Precision);
    }

    private static double LineDistance(Point point, Point a, Point b) => Math.Abs((b - a).Cross(point - a)) / (b - a).Length;

    [TestMethod]
    public void PointsInLineAreMovedStraightSideways() =>
        Assert.AreEqual(new Point(500, 45), Open(new(0, 0), new(500, 0), new(1000, 0)).Offset(45).Points[1]);

    [TestMethod]
    public void RepeatedPointsAreLeftOut() =>
        Assert.HasCount(2, Open(new(0, 0), new(0, 0), new(1000, 0)).Offset(45).Points);

    [TestMethod]
    public void ClosedPolylineIsNotOffset() =>
        Assert.ThrowsExactly<InvalidOperationException>(() => new Polyline([new(0, 0), new(100, 0), new(100, 100)], isClosed: true).Offset(10));
}
