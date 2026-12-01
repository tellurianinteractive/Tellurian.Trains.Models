namespace Tellurian.Trains.Models.Drawings.Tests;

/// <summary>Whether a hole lies wholly within a plate: 400 mm wide, its top 4 mm below rail top at the sides rising to rail top in the middle, 100 mm deep.</summary>
[TestClass]
public sealed class PlateShapeEnclosesTests
{
    private const double Radius = 4;
    private static readonly PlateShape Plate = new([new(-200, -4), new(0, 0), new(200, -4)], -104);

    [TestMethod]
    public void HoleInsideThePlateIsEnclosed() => Assert.IsTrue(Plate.Encloses(new(-150, -40), Radius));

    [TestMethod]
    public void HoleTouchingASideIsEnclosed() => Assert.IsTrue(Plate.Encloses(new(-200 + Radius, -40), Radius));

    [TestMethod]
    public void HoleAcrossASideIsNotEnclosed() => Assert.IsFalse(Plate.Encloses(new(-198, -40), Radius));

    [TestMethod]
    public void HoleOutsideASideIsNotEnclosed() => Assert.IsFalse(Plate.Encloses(new(250, -40), Radius));

    [TestMethod]
    public void HoleAcrossTheBottomIsNotEnclosed() => Assert.IsFalse(Plate.Encloses(new(0, -102), Radius));

    [TestMethod]
    public void HoleAcrossTheUpperEdgeIsNotEnclosed() => Assert.IsFalse(Plate.Encloses(new(-190, -6), Radius));

    [TestMethod]
    public void HoleBelowTheRaisedMiddleIsEnclosed() => Assert.IsTrue(Plate.Encloses(new(0, -1 - Radius), Radius));
}
