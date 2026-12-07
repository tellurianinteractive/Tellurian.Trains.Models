using Tellurian.Trains.Models.Drawings.Tests;

namespace Tellurian.Trains.Models.Drawings.Components.Tests;

[TestClass]
public sealed class EndProfilePlacementTests
{
    private static Catalogue Catalogue => SampleCatalogue.Instance;

    private static ModuleDrawing Drawing => TestModules.TemplateStation().Drawing;

    [TestMethod]
    public void EveryExitsEndProfileIsPlacedBesideIt()
    {
        var placed = EndProfilePlacement.Placed(Drawing, Catalogue.FindEndProfile);

        Assert.HasCount(Drawing.Exits.Count, placed);
    }

    [TestMethod]
    public void AnEndProfileLiesOutsideItsPlateWithItsTopTowardsIt()
    {
        foreach (var placed in EndProfilePlacement.Placed(Drawing, Catalogue.FindEndProfile))
        {
            var pose = placed.Exit.Pose;
            Assert.IsTrue(placed.XAxis.IsCloseTo(pose.Left), "Along the plate, as seen from outside.");
            Assert.IsTrue(placed.YAxis.IsCloseTo(-pose.Forward), "Its top towards the plate.");
            // Rail top on the centre line lies outside the plate, at least the gap away.
            var railTop = placed.ToPlan(Point.Origin) - pose.Position;
            Assert.IsGreaterThanOrEqualTo(EndProfilePlacement.Gap - Precision, railTop.Dot(pose.Forward));
            Assert.AreEqual(0, railTop.Dot(pose.Left), Precision);
            // All of its outline is outside the plate, the gap away or more.
            var outline = placed.Profile.Outline!.ToPath().Bounds;
            foreach (var corner in new[] { outline.Min, outline.Max, new Point(outline.Min.X, outline.Max.Y), new Point(outline.Max.X, outline.Min.Y) })
                Assert.IsGreaterThanOrEqualTo(EndProfilePlacement.Gap - Precision, (placed.ToPlan(corner) - pose.Position).Dot(pose.Forward));
        }
    }

    [TestMethod]
    public void AnEndProfileIsNeverMirrored()
    {
        foreach (var placed in EndProfilePlacement.Placed(Drawing, Catalogue.FindEndProfile))
        {
            // A turn keeps the handedness: X turned a quarter anticlockwise is Y.
            Assert.IsTrue(placed.XAxis.LeftNormal.IsCloseTo(placed.YAxis));
        }
    }

    [TestMethod]
    public void AnExitWhoseEndProfileIsntFoundIsLeftOut() =>
        Assert.IsEmpty(EndProfilePlacement.Placed(Drawing, _ => null));

    [TestMethod]
    public void APlateWithoutAnEndProfileGetsARectangleAsWideAsItOutside()
    {
        var plate = new ModuleEndPlate { Id = 1, Pose = new(new Point(1000, 0), Angle.Zero), Width = 500 };
        var drawing = new ModuleDrawing { EndPlates = [plate] };

        var missing = EndProfilePlacement.Missing(drawing).Single();

        Assert.AreSame(plate, missing.Plate);
        Assert.AreEqual(1000 + EndProfilePlacement.Gap, missing.Bounds.Min.X, Precision);
        Assert.AreEqual(1000 + EndProfilePlacement.Gap + EndProfilePlacement.MissingDepth, missing.Bounds.Max.X, Precision);
        Assert.AreEqual(500, missing.Bounds.Height, Precision);
        Assert.AreEqual(1000 + EndProfilePlacement.Gap + EndProfilePlacement.MissingDepth / 2, missing.Centre.X, Precision);
    }

    [TestMethod]
    public void APlateWithAnEndProfileIsntMissingOne()
    {
        var plate = new ModuleEndPlate { Id = 1, Pose = new(new Point(1000, 0), Angle.Zero), Width = 500 };
        var exit = new ModuleExit { Label = "A", PlateId = 1, EndProfile = new(Guid.NewGuid(), "X"), Pose = plate.Pose };
        var drawing = new ModuleDrawing { EndPlates = [plate, new ModuleEndPlate { Id = 2, Pose = new(Point.Origin, Angle.Half), Width = 500 }], Exits = [exit] };

        Assert.AreEqual(2, drawing.PlatesWithoutEndProfile().Single().Id);
        Assert.AreEqual(2, EndProfilePlacement.Missing(drawing).Single().Plate.Id);
    }
}
