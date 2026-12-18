namespace Tellurian.Trains.Models.Drawings.Tests;

/// <summary>Where the walking paths that belong to a module run, in its coordinates (HP-18).</summary>
[TestClass]
public sealed class WalkingPathGeometryTests
{
    private const double Length = 1000, Width = 500, PathWidth = 600, Depth = 800, Precision = 1e-6;

    /// <summary>A rectangular module along X with its front side (0) along y = 0 and its back side (1) along y = 500, both counter-clockwise.</summary>
    private static ModuleDrawing Module() => new()
    {
        MainPath = PathDrawing.Polyline([new(0, Width / 2), new(Length, Width / 2)]),
        Sides =
        [
            new() { Path = PathDrawing.Polyline([new(0, 0), new(Length, 0)]) },
            new() { Path = PathDrawing.Polyline([new(Length, Width), new(0, Width)]) },
        ],
    };

    [TestMethod]
    public void APathAlongASideIsHalfItsWidthOutsideIt()
    {
        var path = Module().WalkingPathAlong(1, PathWidth)!;

        CollectionAssert.AreEqual(new[] { new Point(Length, Width + PathWidth / 2), new Point(0, Width + PathWidth / 2) }, path.Points.ToArray());
    }

    [TestMethod]
    public void APathGoesRoundTheOperatorSpaceOfItsSide()
    {
        var module = Module();
        // An operator space along the middle of the front side, from 250 to 750 mm.
        module.OperatorSpaces.Add(new() { Attachment = new() { SideIndex = 0, From = 250, To = 750 }, Depth = Depth, Area = PathDrawing.Rectangle(new Point(Length / 2, -Depth / 2), 500, Depth, Angle.Zero) });

        var path = module.WalkingPathAlong(0, PathWidth)!.Points;
        var (near, far) = (-PathWidth / 2, -(Depth + PathWidth / 2));

        CollectionAssert.AreEqual(
            new[] { new Point(0, near), new Point(250, near), new Point(250, far), new Point(750, far), new Point(750, near), new Point(Length, near) },
            path.ToArray());
        Assert.HasCount(2, module.WalkingPathAlong(1, PathWidth)!.Points, "the back side has no operator space");
    }

    [TestMethod]
    public void AnOperatorSpaceDrawnByHandBelongsToTheNearestSide()
    {
        var module = Module();
        module.OperatorSpaces.Add(new() { Area = PathDrawing.Rectangle(new Point(Length / 2, Width + 300), Length, 600, Angle.Zero) });

        Assert.AreEqual(600, module.OperatorSpaceDepths(1).Single().Depth, Precision);
        Assert.IsEmpty(module.OperatorSpaceDepths(0));
    }

    [TestMethod]
    public void APathThroughADuckUnderCrossesTheTrackToThePathsAlongTheSides()
    {
        var module = Module();
        module.DuckUnderAreas.Add(new() { Area = PathDrawing.Rectangle(new Point(400, Width / 2), 200, Width, Angle.Zero) });
        module.OperatorSpaces.Add(new() { Attachment = new() { SideIndex = 1 }, Depth = Depth, Area = PathDrawing.Rectangle(new Point(Length / 2, Width + Depth / 2), Length, Depth, Angle.Zero) });

        var path = module.WalkingPathThrough(0, PathWidth)!.Points;

        Assert.HasCount(2, path);
        var (low, high) = path[0].Y < path[1].Y ? (path[0], path[1]) : (path[1], path[0]);
        Assert.AreEqual(400, low.X, Precision);
        Assert.AreEqual(400, high.X, Precision);
        Assert.AreEqual(-PathWidth / 2, low.Y, Precision, "to the centre of the path along the front");
        Assert.AreEqual(Width + Depth + PathWidth / 2, high.Y, Precision, "to the centre of the path outside the operator space at the back");
    }

    [TestMethod]
    public void ThereIsNoPathWhereTheModuleHasNoSuchSideOrArea()
    {
        Assert.IsNull(Module().WalkingPathAlong(2, PathWidth));
        Assert.IsNull(Module().WalkingPathThrough(0, PathWidth));
    }
}
