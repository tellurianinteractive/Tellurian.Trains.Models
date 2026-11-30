using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Models.Drawings.Tests;

/// <summary>A locality's walls, obstacles, doors and areas, moved from Module Draw (survey step 5).</summary>
[TestClass]
public sealed class LocalityDrawingTests
{
    private const double Width = 12000;
    private const double Depth = 8000;

    /// <summary>A 12 × 8 m locality with two pillars, furniture, a door, an emergency exit and a no-go zone.</summary>
    private static LocalityDrawing Club()
    {
        var locality = LocalityDrawing.Rectangle("Club locality", Width, Depth);
        locality.Add(Obstacle.RoundPillar(new(4000, 4000), 400));
        locality.Add(Obstacle.RectangularPillar(new(8000, 4000), 300, 500, new(15)));
        locality.Add(new Obstacle { Kind = ObstacleKind.Furniture, Area = PathDrawing.Rectangle(new(11000, 7000), 2000, 1000, Angle.Zero) });
        locality.Add(new Door { Position = new(new(1500, 0), new(90)), Width = 1000, IsModuleEntrance = true });
        locality.Add(new Door { Kind = DoorKind.EmergencyExit, Position = new(new(Width, 4000), new(180)), Width = 1200, KeepFreeDepth = 1500 });
        locality.Add(new NoGoZone { Area = PathDrawing.Rectangle(new(6000, 7800), 800, 400, Angle.Zero), Reason = "Fire hose cabinet" });
        return locality;
    }

    [TestMethod]
    public void RectangleHasFourWallsCounterClockwise()
    {
        var locality = LocalityDrawing.Rectangle("Hall", Width, Depth);
        Assert.AreEqual(4, locality.WallCount);
        Assert.IsTrue(locality.Outline.IsClosed);
        Assert.IsTrue(locality.Wall(1).Start.IsCloseTo(new(Width, 0), Precision));
        Assert.IsTrue(locality.Wall(1).End.IsCloseTo(new(Width, Depth), Precision));
        Assert.AreEqual(2 * (Width + Depth), locality.Outline.ToPath().Length, Precision);
    }

    [TestMethod]
    public void ACopyWithANewNameIsALocalityDrawingOfItsOwn()
    {
        var original = Club().With(l =>
        {
            l.Address = "Storgatan 1";
            l.Revision = 4;
            l.RevisionLog = [new() { Name = "Anna", Date = new(2026, 11, 1) }];
            l.ExternalReferences = ExternalReferences.WithModuleRegistryId(null, ExternalReferences.LocalityId, 17);
        });

        var copy = original.Copy("Other locality");

        Assert.AreNotEqual(original.Id, copy.Id);
        Assert.AreEqual(("Other locality", "Storgatan 1", 0), (copy.Name, copy.Address, copy.Revision));
        Assert.IsNull(copy.ExternalReferences);
        Assert.IsEmpty(copy.RevisionLog);
        Assert.HasCount(original.Obstacles.Count, copy.Obstacles);
        Assert.AreEqual(("Club locality", 4), (original.Name, original.Revision), "The original is unchanged.");
        Assert.IsNotNull(original.ExternalReferences);
    }

    [TestMethod]
    public void MissingWallIsRefused()
    {
        var locality = LocalityDrawing.Rectangle("Hall", Width, Depth);
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => locality.Wall(4));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => locality.Wall(-1));
    }

    [TestMethod]
    public void RoundPillarIsACircle()
    {
        var pillar = Obstacle.RoundPillar(new(4000, 3000), 400);
        var path = pillar.Area.ToPath();
        Assert.AreEqual(ObstacleKind.Pillar, pillar.Kind);
        Assert.IsTrue(path.IsClosed);
        Assert.AreEqual(Math.PI * 400, path.Length, Precision);
        Assert.AreEqual(400, path.Bounds.Width, Precision);
        Assert.IsTrue(path.Bounds.Center.IsCloseTo(new(4000, 3000), Precision));
    }

    [TestMethod]
    public void RectangularPillarIsCentredAndTurned()
    {
        var bounds = Obstacle.RectangularPillar(new(8000, 4000), 300, 500, new(90)).Area.ToPath().Bounds;
        Assert.AreEqual(500, bounds.Width, Precision);
        Assert.AreEqual(300, bounds.Height, Precision);
        Assert.IsTrue(bounds.Center.IsCloseTo(new(8000, 4000), Precision));
    }

    [TestMethod]
    public void RecognisesPillarShapes()
    {
        Assert.IsTrue(Obstacle.RoundPillar(new(4000, 3000), 400).TryGetCircle(out var center, out var diameter));
        Assert.IsTrue(center.IsCloseTo(new(4000, 3000), Precision));
        Assert.AreEqual(400, diameter, Precision);
        Assert.IsFalse(Obstacle.RoundPillar(new(4000, 3000), 400).TryGetRectangle(out _, out _, out _, out _));

        var square = Obstacle.RectangularPillar(new(8000, 4000), 300, 500, new(15));
        Assert.IsFalse(square.TryGetCircle(out _, out _));
        Assert.IsTrue(square.TryGetRectangle(out var squareCenter, out var width, out var depth, out var rotation));
        Assert.IsTrue(squareCenter.IsCloseTo(new(8000, 4000), Precision));
        Assert.AreEqual(300, width, Precision);
        Assert.AreEqual(500, depth, Precision);
        Assert.AreEqual(15, rotation.Degrees, Precision);
    }

    [TestMethod]
    public void AQuadrilateralThatIsNoRectangleIsNotRecognisedAsOne()
    {
        var area = PathDrawing.Polyline([new(0, 0), new(1000, 0), new(1200, 800), new(0, 800)], isClosed: true);
        Assert.IsFalse(area.TryGetRectangle(out _, out _, out _, out _));
    }

    [TestMethod]
    public void KeepFreeZoneIsInFrontOfTheDoor()
    {
        var door = new Door { Position = new(new(2000, 0), new(90)), Width = 1000 };
        var bounds = door.KeepFreeZone().ToPath().Bounds;
        Assert.IsTrue(bounds.Min.IsCloseTo(new(1500, 0), Precision));
        Assert.IsTrue(bounds.Max.IsCloseTo(new(2500, Door.DefaultKeepFreeDepth), Precision));
    }

    [TestMethod]
    public void KeepFreeZoneFollowsTheWall()
    {
        var door = new Door { Position = new(new(Width, 4000), new(180)), Width = 1200, KeepFreeDepth = 1500 };
        var bounds = door.KeepFreeZone().ToPath().Bounds;
        Assert.IsTrue(bounds.Min.IsCloseTo(new(10500, 3400), Precision));
        Assert.IsTrue(bounds.Max.IsCloseTo(new(Width, 4600), Precision));
    }

    [TestMethod]
    public void ItemsGetIdsUniqueAmongTheirKind()
    {
        var locality = Club();
        CollectionAssert.AreEqual(new[] { 1, 2, 3 }, locality.Obstacles.Select(o => o.Id).ToArray());
        CollectionAssert.AreEqual(new[] { 1, 2 }, locality.Doors.Select(d => d.Id).ToArray());
        Assert.AreEqual(1, locality.NoGoZones[0].Id);
    }

    [TestMethod]
    public void AnItemKeepsAFreeIdAndGetsTheNextOneForATakenId()
    {
        var locality = Club();
        Assert.AreEqual(7, locality.Add(Obstacle.RoundPillar(new(2000, 2000), 300).With(o => o.Id = 7)).Id);
        Assert.AreEqual(8, locality.Add(Obstacle.RoundPillar(new(2500, 2000), 300).With(o => o.Id = 2)).Id);
    }

    [TestMethod]
    public void FindsObstaclesById()
    {
        var locality = Club();
        Assert.AreSame(locality.Obstacles[1], locality.FindObstacle(locality.Obstacles[1].Id));
        Assert.IsNull(locality.FindObstacle(99));
    }

    [TestMethod]
    public void ACopyOwnsItsItems()
    {
        var locality = Club();
        var copy = locality.With(h =>
        {
            h.Obstacles[0].Label = "Changed";
            h.Doors.RemoveAt(0);
        });
        Assert.IsNull(locality.Obstacles[0].Label);
        Assert.HasCount(2, locality.Doors);
        Assert.AreEqual("Changed", copy.Obstacles[0].Label);
        Assert.HasCount(1, copy.Doors);
    }

    [TestMethod]
    public void DoorOnACounterClockwiseWallHeadsIntoTheLocality()
    {
        var locality = LocalityDrawing.Rectangle("Hall", Width, Depth);
        Assert.IsTrue(locality.PoseOnWall(new(3000, -200)).IsCloseTo(new(new(3000, 0), new(90)), Precision));
        Assert.IsTrue(locality.PoseOnWall(new(11900, 5000)).IsCloseTo(new(new(Width, 5000), new(180)), Precision));
    }

    [TestMethod]
    public void DoorOnAClockwiseWallHeadsIntoTheLocality()
    {
        var outline = PathDrawing.Polyline([new(0, 0), new(0, Depth), new(Width, Depth), new(Width, 0)], isClosed: true);
        Assert.IsTrue(LocalityDrawing.PoseOnWall(outline, new(3000, 100)).IsCloseTo(new(new(3000, 0), new(90)), Precision));
    }

    [TestMethod]
    public void DoorsMoveWithTheirWall()
    {
        var locality = Club();
        var moved = locality.With(h => h.SetOutline(PathDrawing.Rectangle(Width, Depth, new Transform(Angle.Zero, new(0, -500)))));
        Assert.IsTrue(moved.Doors[0].Position.Position.IsCloseTo(new(1500, -500), Precision));
        Assert.IsTrue(locality.Doors[0].Position.Position.IsCloseTo(new(1500, 0), Precision), "The locality copied from is unchanged.");
        Assert.AreEqual(locality.Doors[0].Position.Heading.Degrees, moved.Doors[0].Position.Heading.Degrees, Precision);
    }

    [TestMethod]
    public void OpenWallsAreRefused()
    {
        var locality = LocalityDrawing.Rectangle("Hall", Width, Depth);
        Assert.ThrowsExactly<ArgumentException>(() => locality.SetOutline(PathDrawing.Polyline([new(0, 0), new(100, 0), new(100, 100)])));
    }

    [TestMethod]
    public void FloorAreaOfARectangle() =>
        Assert.AreEqual(Width * Depth, LocalityDrawing.Rectangle("Hall", Width, Depth).FloorArea, Precision);

    [TestMethod]
    public void EffectiveFloorAreaLeavesOutObstaclesDoorsAndZones()
    {
        var locality = LocalityDrawing.Rectangle("Hall", Width, Depth);
        locality.Add(Obstacle.RectangularPillar(new(4000, 4000), 400, 400));
        locality.Add(new Door { Position = new(new(2000, 0), new(90)), Width = 1000, KeepFreeDepth = 1000 });
        locality.Add(new NoGoZone { Area = PathDrawing.Rectangle(new(10000, 6000), 1000, 1000, Angle.Zero), Reason = "Fire hose" });
        Assert.AreEqual(Width * Depth - 400 * 400 - 1000 * 1000 - 1000 * 1000, locality.EffectiveFloorArea, locality.FloorArea * RelativeArea);
    }

    [TestMethod]
    public void EffectiveFloorAreaCountsOverlapsOnce()
    {
        var locality = LocalityDrawing.Rectangle("Hall", Width, Depth);
        // The pillar stands inside the no-go zone, which reaches 500 mm outside the walls.
        locality.Add(Obstacle.RectangularPillar(new(1000, 4000), 400, 400));
        locality.Add(new NoGoZone { Area = PathDrawing.Rectangle(new(500, 4000), 2000, 1000, Angle.Zero), Reason = "Stage" });
        Assert.AreEqual(Width * Depth - 1500 * 1000, locality.EffectiveFloorArea, locality.FloorArea * RelativeArea);
    }

    [TestMethod]
    public void EffectiveFloorAreaWithoutRoundPillarIsCloseToTheCircle()
    {
        var locality = LocalityDrawing.Rectangle("Hall", Width, Depth);
        locality.Add(Obstacle.RoundPillar(new(4000, 4000), 400));
        Assert.AreEqual(Width * Depth - Math.PI * 200 * 200, locality.EffectiveFloorArea, locality.FloorArea * RelativeArea);
    }
}
