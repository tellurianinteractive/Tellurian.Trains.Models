using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Models.Drawings.Tests;

/// <summary>A module stands on its own on three legs or more, and two joined to each other with fewer than two each can't stand.</summary>
[TestClass]
public class ModuleLegsTests
{
    private static readonly PathDrawing Area = PathDrawing.Polyline([new(0, -100), new(100, -100), new(100, 100), new(0, 100), new(0, -100)]);

    /// <summary>A plain module as long as <paramref name="length"/> along its main path, with <paramref name="legs"/> given by its owner.</summary>
    private static Module Plain(double length, int? legs = null) => new()
    {
        Name = "Plain",
        Drawing = new() { MainPath = PathDrawing.Polyline([Point.Origin, new(length, 0)]), NumberOfLegs = legs },
    };

    /// <summary>A module without main path, whose two exits are <paramref name="length"/> apart.</summary>
    private static Module WithoutMainPath(double length) => new()
    {
        Name = "Wedge",
        Drawing = new()
        {
            Exits =
            [
                new() { Label = "A", Direction = ExitSide.Left, Pose = new(Point.Origin, new Angle(180)) },
                new() { Label = "B", Direction = ExitSide.Right, Pose = new(new(length, 0), Angle.Zero) },
            ],
        },
    };

    private static Module DuckUnder(double length) => Plain(length).With(m => m.Drawing.DuckUnderAreas = [new() { Area = Area }]);

    private static Module Station(double length) => Plain(length).With(m => m.OperationLocation = new Tellurian.Trains.Models.Layouts.Station { Name = "Tellby", Signature = "Tby" });

    [TestMethod]
    public void TheOwnersNumberOfLegsIsUsed()
    {
        Assert.AreEqual(2, ModuleLegs.Of(Plain(1000, 2)));
        Assert.AreEqual(3, ModuleLegs.Of(DuckUnder(1600).With(m => m.Drawing.NumberOfLegs = 3)));
        Assert.IsFalse(ModuleLegs.IsEstimated(Plain(1000, 2)));
        Assert.IsTrue(ModuleLegs.IsEstimated(Plain(1000)));
    }

    [TestMethod]
    public void AModuleIsAssumedToHaveFourLegs() => Assert.AreEqual(ModuleLegs.Usual, ModuleLegs.Of(Plain(ModuleLegs.ShortLength)));

    [TestMethod]
    public void AShortModuleIsAssumedToHaveNoLegs()
    {
        Assert.AreEqual(0, ModuleLegs.Of(Plain(ModuleLegs.ShortLength - 1)));
        Assert.AreEqual(0, ModuleLegs.Of(WithoutMainPath(196)), "without main path, the distance between its exits");
        Assert.AreEqual(ModuleLegs.Usual, ModuleLegs.Of(WithoutMainPath(600)));
    }

    [TestMethod]
    public void ADuckUnderIsAssumedToHaveNoLegs() => Assert.AreEqual(0, ModuleLegs.Of(DuckUnder(1600)));

    [TestMethod]
    public void AStationIsAssumedToHaveLegs() => Assert.AreEqual(ModuleLegs.Usual, ModuleLegs.Of(Station(300)));

    [TestMethod]
    public void AModuleWithoutLengthIsAssumedToHaveFourLegs() => Assert.AreEqual(ModuleLegs.Usual, ModuleLegs.Of(new Module { Name = "Empty" }));

    [TestMethod]
    [DataRow(0, false)]
    [DataRow(2, false)]
    [DataRow(3, true)]
    [DataRow(4, true)]
    public void AModuleStandsOnItsOwnOnThreeLegsOrMore(int legs, bool stands) =>
        Assert.AreEqual(stands, ModuleLegs.StandsOnItsOwn(Plain(1000, legs)));

    [TestMethod]
    [DataRow(0, 0, true)]
    [DataRow(0, 1, true)]
    [DataRow(1, 1, true)]
    [DataRow(0, 2, false)]
    [DataRow(1, 2, false)]
    [DataRow(0, 4, false)]
    public void ModulesJoinedWithFewerThanTwoLegsEachCantStand(int first, int second, bool tooFew)
    {
        Assert.AreEqual(tooFew, ModuleLegs.TooFewTogether(Plain(1000, first), Plain(1000, second)));
        Assert.AreEqual(tooFew, ModuleLegs.TooFewTogether(Plain(1000, second), Plain(1000, first)));
    }

    [TestMethod]
    public void AShortModuleJoinedToADuckUnderCantStand() =>
        Assert.IsTrue(ModuleLegs.TooFewTogether(WithoutMainPath(196), DuckUnder(1600)));
}
