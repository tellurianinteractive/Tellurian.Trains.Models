namespace Tellurian.Trains.Models.Drawings.Tests.Components;

/// <summary>The measures of an area, drawn outside it.</summary>
[TestClass]
public sealed class AreaDimensionsTests
{
    private const double Precision = 1e-6, Offset = 200;

    [TestMethod]
    public void ARectangleHasItsWidthAndDepthMeasured()
    {
        var area = PathDrawing.Rectangle(new Point(5000, 3000), 3000, 2000, Angle.Zero);

        var dimensions = AreaDimensions.Of(area, Offset);

        CollectionAssert.AreEquivalent(new[] { 3000.0, 2000.0 }, dimensions.Select(d => Math.Round(d.Length, 6)).ToArray());
        Assert.IsTrue(dimensions.All(d => IsOutside(area, d)));
    }

    [TestMethod]
    public void EachStraightSideOfAnotherShapeIsMeasuredOutsideIt()
    {
        // Clockwise, unlike the rectangle above, so that the dimensions are on the other side of the direction of its sides.
        var area = PathDrawing.Polyline([new(0, 0), new(0, 1000), new(2000, 1000), new(3000, 0)], isClosed: true);

        var dimensions = AreaDimensions.Of(area, Offset);

        Assert.HasCount(4, dimensions);
        Assert.AreEqual(Math.Sqrt(2) * 1000, dimensions[2].Length, Precision);
        Assert.IsTrue(dimensions.All(d => IsOutside(area, d)));
    }

    [TestMethod]
    public void AnOpenPathIsNotMeasured() =>
        Assert.IsEmpty(AreaDimensions.Of(PathDrawing.Polyline([new(0, 0), new(1000, 0)]), Offset));

    private static bool IsOutside(PathDrawing area, Dimension dimension)
    {
        var (start, end) = dimension.Line();
        return !area.Tessellate().Contains(Point.Lerp(start, end, 0.5));
    }
}
