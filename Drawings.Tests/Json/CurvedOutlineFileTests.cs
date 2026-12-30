using Tellurian.Trains.Models.Drawings.Components.Tests;

namespace Tellurian.Trains.Models.Drawings.Json.Tests;

/// <summary>
/// Curved modules whose sections are cut from the whole outline, which ends with the arc of a side: the arc doesn't end
/// exactly at the start of the outline when it is worked out from the rounded numbers of a file.
/// </summary>
[TestClass]
public sealed class CurvedOutlineFileTests
{
    private const double PlateWidth = 280;

    [TestMethod]
    [DataRow(993, 46.3)]
    [DataRow(993, -46.3)]
    [DataRow(550, 22.5)]
    [DataRow(2000, 30)]
    [DataRow(3000, 90)]
    public void AReopenedCurveHasAClosedOutline(double radius, double angle)
    {
        var saved = Curve(radius, angle);

        var section = Reopened(saved).Drawing.Sections.Single().Outline;

        Assert.IsInstanceOfType<ArcStep>(section.Steps[^1]);
        var (expected, actual) = (saved.Drawing.Sections.Single().Outline.ToPath(), section.ToPath());
        Assert.IsTrue(actual.IsClosed);
        Assert.AreEqual(expected.Length, actual.Length, Tolerance.Written);
        Assert.AreEqual(expected.Bounds.Width, actual.Bounds.Width, Tolerance.Written);
        Assert.AreEqual(expected.Bounds.Height, actual.Bounds.Height, Tolerance.Written);
    }

    [TestMethod]
    public async Task AReopenedCurveIsShown()
    {
        var module = Reopened(Curve(993, 46.3));

        var html = await StaticRendering.RenderAsync<ModuleView>(new Dictionary<string, object?> { [nameof(ModuleView.Module)] = module });

        StringAssert.Contains(html, "<svg");
    }

    [TestMethod]
    [DataRow(false, DisplayName = "Cut from the sides")]
    [DataRow(true, DisplayName = "Cut from the only section")]
    public void AReopenedCurveCanBeDividedSavedAndReopened(bool fromSection)
    {
        var module = Reopened(Curve(993, 46.3));
        var outline = fromSection ? module.Drawing.Sections.Single().Outline.ToPath() : ModuleGeometry.Outline(module.Drawing, _ => null)!;
        var joints = ModuleSections.EqualSections(outline, module.Drawing.MainPath!, 3)!;

        var divided = ModuleSections.WithJoints(module.Drawing, outline, joints);

        Assert.IsNotNull(divided);
        var sections = Reopened(module.With(m => m.Drawing = divided)).Drawing.Sections;
        Assert.HasCount(3, sections);
        var whole = Math.Abs(outline.Tessellate().SignedArea);
        Assert.AreEqual(whole, sections.Sum(s => Math.Abs(s.Outline.Tessellate().SignedArea)), whole * 0.001);
    }

    private static Module Reopened(Module module) =>
        DrawingFileSerializer.DeserializeModule(DrawingFileSerializer.Serialize(ModuleFileContent.Create(module, _ => null))).Module;

    /// <summary>A module of one curve, turning left with a positive <paramref name="angle"/>, as one section cut from its whole outline.</summary>
    private static Module Curve(double radius, double angle)
    {
        var main = new PathBuilder(Pose.Origin).Curve(radius, angle).Build();
        var first = new ModuleEndPlate { Id = 1, Pose = new(Point.Origin, Angle.Half), Width = PlateWidth };
        var second = new ModuleEndPlate { Id = 2, Pose = main.EndPose, Width = PlateWidth };
        var drawing = new ModuleDrawing
        {
            MainPath = PathDrawing.From(main),
            EndPlates = [first, second],
            Sides =
            [
                new() { FromPlate = 1, ToPlate = 2, Path = PathDrawing.From(main.Offset(-PlateWidth / 2)) },
                new() { FromPlate = 2, ToPlate = 1, Path = PathDrawing.From(main.Offset(PlateWidth / 2).Reversed()) },
            ],
        };
        var outline = ModuleGeometry.Outline(drawing, _ => null)!;
        return new() { Name = "Curve", Drawing = ModuleSections.WithJoints(drawing, outline, [])! };
    }
}
