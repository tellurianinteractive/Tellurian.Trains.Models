using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Models.Drawings.Tests;

/// <summary>Two points in the same place: the line between them is accepted in every drawing, and reported as a problem.</summary>
[TestClass]
public sealed class LinesWithoutLengthTests
{
    private const double Side = 1000;

    /// <summary>A square with the corner at <paramref name="corner"/> twice, so the line from it has no length.</summary>
    private static PathDrawing SquareWithDoubleCorner(int corner)
    {
        List<Point> points = [new(0, 0), new(Side, 0), new(Side, Side), new(0, Side)];
        points.Insert(corner, points[corner]);
        return new() { Start = points[0], Steps = [.. points.Skip(1).Append(points[0]).Select(p => new LineStep(p))], IsClosed = true };
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(1)]
    [DataRow(2)]
    [DataRow(3)]
    public void WallWithoutLengthIsAcceptedAndReported(int corner)
    {
        var locality = LocalityDrawing.Rectangle("Hall", Side, Side);
        locality.Add(new Door { Position = new(new(Side, Side / 2), new(180)), Width = 100 });
        locality.Add(new Door { Position = new(new(0, 0), new(90)), Width = 100 });

        locality.SetOutline(SquareWithDoubleCorner(corner));

        Assert.AreEqual(5, locality.WallCount);
        Assert.AreEqual(Side * Side, locality.FloorArea, Precision);
        Assert.IsTrue(locality.Doors[0].Position.Heading.IsCloseTo(new(180)), "The door still faces into the locality.");
        var inward = locality.Doors[1].Position.Heading.Degrees;
        Assert.IsTrue(Math.Abs(inward - 90) < Precision || Math.Abs(inward) < Precision, $"In the corner it faces in from one of the two walls, not {inward}.");
        Assert.IsTrue(locality.Wall(locality.WallPositionOf(new(0, 0)).Wall).HasLength, "No door is in a wall without length.");
        Assert.AreEqual(new LocalityDrawingProblem(LocalityDrawingProblemCode.WallWithoutLength, 0, corner), LocalityDrawingValidation.Validate(locality).Single());
    }

    [TestMethod]
    public void DoorPlacedInAWallWithoutLengthFacesIntoTheLocality()
    {
        var locality = LocalityDrawing.Rectangle("Hall", Side, Side);
        locality.SetOutline(SquareWithDoubleCorner(2));

        var pose = locality.PoseOnWall(2, 0);

        Assert.IsTrue(pose.Position.IsCloseTo(new(Side, Side), Precision));
        Assert.IsTrue(locality.Outline.Tessellate().Contains(pose.Advanced(1).Position));
    }

    [TestMethod]
    public void ObstacleAndNoGoZoneSidesWithoutLengthAreReported()
    {
        var locality = LocalityDrawing.Rectangle("Hall", 5 * Side, 5 * Side);
        locality.Add(Obstacle.RoundPillar(new(4 * Side, 4 * Side), 100));
        locality.Add(new Obstacle { Kind = ObstacleKind.Furniture, Area = SquareWithDoubleCorner(1) });
        locality.Add(new NoGoZone { Area = SquareWithDoubleCorner(3), Reason = "Test" });

        LocalityDrawingProblem[] expected =
        [
            new(LocalityDrawingProblemCode.ObstacleSideWithoutLength, 1, 1),
            new(LocalityDrawingProblemCode.NoGoZoneSideWithoutLength, 0, 3),
        ];
        CollectionAssert.AreEqual(expected, LocalityDrawingValidation.Validate(locality).ToArray());
    }

    [TestMethod]
    public void RectangularLocalityHasNoProblems() => Assert.IsEmpty(LocalityDrawingValidation.Validate(LocalityDrawing.Rectangle("Hall", Side, Side)));

    [TestMethod]
    public void CornersCanBeInsertedInAndMovedFromALineWithoutLength()
    {
        var corners = PathCorners.From(SquareWithDoubleCorner(2));

        Assert.AreEqual(0, corners.LengthOf(2));
        Assert.HasCount(2, corners.WithCornerInserted(2).ToDrawing().StepsWithoutLength());
        Assert.IsEmpty(corners.WithCorner(2, new(Side, Side / 2)).ToDrawing().StepsWithoutLength());
        Assert.IsEmpty(corners.WithoutCorner(2)!.ToDrawing().StepsWithoutLength());
    }

    [TestMethod]
    public void PathPassesOverLinesWithoutLengthForItsDirection()
    {
        Point a = new(0, 0), b = new(0, 100), c = new(0, 200);
        var path = new SegmentPath([new LineSegment(a, a), new LineSegment(a, b), new LineSegment(b, b), new LineSegment(b, c), new LineSegment(c, c)]);

        foreach (var heading in new[] { path.StartPose.Heading, path.EndPose.Heading, path.PoseAt(0).Heading, path.PoseAt(100).Heading, path.Project(a).Pose.Heading })
            Assert.IsTrue(heading.IsCloseTo(new(90)), $"{heading}");
        Assert.IsTrue(path.IsTangentContinuous());
        Assert.IsTrue(path.Offset(10).End.IsCloseTo(new(-10, 200), Precision));
    }

    [TestMethod]
    public void PathOfOnlyALineWithoutLengthIsAPoint()
    {
        var path = new SegmentPath([new LineSegment(new(5, 5), new(5, 5))]);

        Assert.AreEqual(0, path.Length);
        Assert.IsTrue(path.Project(new(8, 9)).Pose.Position.IsCloseTo(new(5, 5), Precision));
    }

    [TestMethod]
    public void TrackLineWithoutLengthIsReportedWhereItIs()
    {
        var module = TestModules.SampleStraight();
        var at = new Point(module.Drawing.TrackElements[0].Routes()[0].Start.X + 300, 5000);
        var drawing = module.Drawing.With(d => d.TrackElements =
            [.. d.TrackElements, new FlexTrack { Path = PathDrawing.Polyline([at, at + new Vector(100, 0), at + new Vector(100, 0), at + new Vector(200, 0)]) }]);

        var problem = TrackPlanCheck.Problems(drawing, SampleCatalogue.Instance.FindEndProfile, 0.5).Single();

        Assert.AreEqual(TrackPlanProblemCode.LineWithoutLength, problem.Code);
        Assert.IsTrue(problem.At.IsCloseTo(at + new Vector(100, 0), Precision));
    }

    [TestMethod]
    public void OutlineLineWithoutLengthIsReportedWhereItIs()
    {
        var drawing = TestModules.SampleStraight().Drawing;
        Assert.IsEmpty(ModuleGeometry.OutlineLinesWithoutLength(drawing));
        var path = drawing.Sides[0].Path.ToPath();
        var middle = path.PoseAt(path.Length / 2).Position;
        var changed = drawing.With(d => d.Sides = [d.Sides[0].With(s => s.Path = PathDrawing.Polyline([path.Start, middle, middle, path.End])), .. d.Sides.Skip(1)]);

        Assert.IsTrue(ModuleGeometry.OutlineLinesWithoutLength(changed).Single().IsCloseTo(middle, Precision));
        Assert.IsNotNull(ModuleGeometry.Outline(changed, SampleCatalogue.Instance.FindEndProfile));
    }

    [TestMethod]
    public void PlateEdgeLineWithoutLengthIsReported()
    {
        var plate = new PlateShape([new(-100, -10), new(0, -10), new(0, -10), new(100, -10)], -80);
        var profile = new EndProfile { Id = Guid.NewGuid(), Designation = "Test", Scale = "H0", Plate = plate };

        Assert.AreEqual(new EndProfileProblem(EndProfileProblemCode.EdgeSegmentWithoutLength, 1, 1), EndProfileValidation.Validate(profile).Single());
    }
}
