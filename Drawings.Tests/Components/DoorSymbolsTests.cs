using static Tellurian.Trains.Models.Layouts.LayoutPartCopying;

namespace Tellurian.Trains.Models.Drawings.Components.Tests;

/// <summary>Where a door's symbols and label are drawn in a locality drawing (<see cref="DoorSymbols"/>).</summary>
[TestClass]
public sealed class DoorSymbolsTests
{
    private const double Width = 12000;
    private const double Depth = 8000;
    private const double DoorWidth = 1000;
    private const double EmergencyExitWidth = 1200;

    private static LocalityDrawing Locality() => LocalityDrawing.Rectangle("Hall", Width, Depth);

    /// <summary>A door in the wall closest to <paramref name="point"/>, heading in, as Module Draw adds one.</summary>
    private static Door AddDoor(Point point, DoorKind kind) =>
        Locality().With(l => l.Add(new Door { Kind = kind, Position = l.PoseOnWall(point), Width = kind == DoorKind.EmergencyExit ? EmergencyExitWidth : DoorWidth })).Doors[0];

    private static Door WithDoor() => AddDoor(new(3000, 100), DoorKind.Door);

    [TestMethod]
    public void EntranceSymbolIsInFrontOfTheDoor()
    {
        var door = WithDoor().With(e => e.IsModuleEntrance = true);
        var zone = door.KeepFreeZone().Tessellate();
        var symbol = DoorSymbols.EntranceSymbol(door);
        Assert.HasCount(10, symbol);
        Assert.IsTrue(symbol.All(zone.Contains), "The whole arrow is in the area kept free in front of the door.");
    }

    [TestMethod]
    public void EmergencySignIsCentredInFrontOfTheExit()
    {
        var exit = AddDoor(new(3000, 0), DoorKind.EmergencyExit);
        var (center, size, _, _) = DoorSymbols.EmergencySign(exit);
        Assert.IsTrue(center.IsCloseTo(new(3000, exit.KeepFreeDepth / 2), Precision));
        Assert.IsTrue(size > 0 && size <= Math.Min(exit.Width, exit.KeepFreeDepth));
    }

    [TestMethod]
    public void EmergencyExitThatIsAModuleEntranceHasSignAndArrowSideBySide()
    {
        var exit = AddDoor(new(3000, 0), DoorKind.EmergencyExit).With(e => e.IsModuleEntrance = true);
        var (center, size, _, _) = DoorSymbols.EmergencySign(exit);
        var arrow = DoorSymbols.EntranceSymbol(exit);
        // The door heads up (+Y), so its left is -X: the sign is to the left of the opening's centre, the arrow to the right.
        Assert.IsTrue(center.X + size / 2 <= 3000 + Precision, "The sign is in the left half.");
        Assert.IsTrue(arrow.All(p => p.X >= 3000 - Precision), "The arrow is in the right half.");
        Assert.IsTrue(arrow.All(exit.KeepFreeZone().Tessellate().Contains));
    }

    [TestMethod]
    [DataRow(1500, 0)]
    [DataRow(Width, 4000)]
    [DataRow(6000, Depth)]
    [DataRow(0, 4000)]
    public void EmergencySignRunsTowardsTheExitAndNeverStandsUpsideDown(double x, double y)
    {
        var exit = AddDoor(new(x, y), DoorKind.EmergencyExit);
        var (_, _, rotation, mirrored) = DoorSymbols.EmergencySign(exit);
        var running = Vector.FromAngle(rotation) * (mirrored ? -1 : 1);
        Assert.IsTrue(running.IsCloseTo(-exit.Position.Forward, Precision), "The figure runs towards the wall.");
        Assert.IsTrue(Vector.FromAngle(rotation + Angle.Quarter).Y >= -Precision, "The sign's top doesn't point down.");
    }
    [TestMethod]
    public void SignAndArrowAreStackedInADeepArea()
    {
        var exit = AddDoor(new(3000, 0), DoorKind.EmergencyExit).With(e => { e.IsModuleEntrance = true; e.KeepFreeDepth = 3000; });
        var (center, size, _, _) = DoorSymbols.EmergencySign(exit);
        var arrow = DoorSymbols.EntranceSymbol(exit);
        Assert.AreEqual(3000, center.X, Precision, "Stacked on the door's centre line.");
        Assert.IsTrue(center.Y + size / 2 <= 1500 + Precision, "The sign is in the half nearest the door.");
        Assert.IsTrue(arrow.All(p => p.Y >= 1500 - Precision), "The arrow is in the half further into the locality.");
        Assert.IsTrue(size > Math.Min(exit.Width / 2, exit.KeepFreeDepth) * 0.8, "Larger than side by side.");
    }

    [TestMethod]
    public void LabelIsBeyondTheSymbols()
    {
        var door = WithDoor().With(e => e.IsModuleEntrance = true);
        var label = DoorSymbols.LabelPosition(door, "Gate", 200);
        Assert.IsTrue(label.Y - 100 >= door.KeepFreeDepth, "The whole text is outside the area in front of the door.");
        Assert.IsTrue(DoorSymbols.EntranceSymbol(door).All(p => p.Y <= door.KeepFreeDepth));
    }

    [TestMethod]
    public void LabelOfADoorAtTheSideClearsTheAreaWithItsWidth()
    {
        var exit = AddDoor(new(Width, 4000), DoorKind.EmergencyExit);
        const double textSize = 200;
        var shortLabel = DoorSymbols.LabelPosition(exit, "E", textSize);
        var longLabel = DoorSymbols.LabelPosition(exit, "Emergency exit 2", textSize);
        Assert.IsTrue(shortLabel.X < Width - exit.KeepFreeDepth, "Beyond the area in front of the exit.");
        Assert.IsTrue(longLabel.X < shortLabel.X - textSize, "A longer text is centred further into the locality.");
        Assert.AreEqual(4000, longLabel.Y, Precision, "Level with the exit.");
    }

}
