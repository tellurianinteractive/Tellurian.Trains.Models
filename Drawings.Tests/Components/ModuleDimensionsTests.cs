using Tellurian.Trains.Models.Drawings.Tests;

namespace Tellurian.Trains.Models.Drawings.Components.Tests;

/// <summary>The measures drawn in a module's plan view (<see cref="ModuleDimensions"/>).</summary>
[TestClass]
public sealed class ModuleDimensionsTests
{
    // A straight module of 1200 mm, auto-drawn with the sample catalogue.
    private static ModuleDrawing Straight() => TestModules.SampleStraight().Drawing;

    [TestMethod]
    public void TheBaseboardsLengthAndDepthAreDimensioned()
    {
        var drawing = Straight();
        var box = ModuleDimensions.Baseboard(drawing);

        var set = ModuleDimensions.Create(drawing, null, gap: 30);

        Assert.HasCount(2, set.Lines);
        Assert.AreEqual(DimensionKind.Horizontal, set.Lines[0].Kind);
        Assert.AreEqual(box.Width, set.Lines[0].Length, 0.001);
        Assert.AreEqual(DimensionKind.Vertical, set.Lines[1].Kind);
        Assert.AreEqual(box.Height, set.Lines[1].Length, 0.001);
        Assert.IsTrue(set.Lines[0].Line().Start.Y < box.Min.Y, "the length is dimensioned below the baseboard");
        Assert.IsNull(set.CurveText, "a straight module has no curve to note");
    }

    [TestMethod]
    public void ACurvedModuleHasItsRadiusAndAngleNoted()
    {
        var drawing = Straight();

        var set = ModuleDimensions.Create(drawing, new ModuleMeasures { Radius = 2000, Angle = 30 }, gap: 30);

        Assert.AreEqual("R 2000 · 30°", set.CurveText);
        Assert.IsNotNull(set.CurveTextAt);
    }

    [TestMethod]
    public void AnEmptyDrawingHasNothingToDimension()
    {
        var set = ModuleDimensions.Create(new ModuleDrawing(), null, gap: 30);

        Assert.IsEmpty(set.Lines);
        Assert.IsTrue(set.Bounds.IsEmpty);
    }
}
