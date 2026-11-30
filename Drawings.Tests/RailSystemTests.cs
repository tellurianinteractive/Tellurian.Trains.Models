using System.Text.Json.Nodes;

namespace Tellurian.Trains.Models.Drawings.Tests;

/// <summary>
/// Two-rail, three-rail and 2/3-rail tracks of end profiles, and the rail system of a layout: which tracks it takes, how
/// that decides the fit of joints, and which modules don't suit it.
/// </summary>
[TestClass]
public sealed class RailSystemTests
{
    private static EndProfile Profile(RailSystem railSystem, bool isTwoRailCompatible = false) =>
        TestProfiles.FremoSingle().With(p =>
        {
            p.Id = Guid.NewGuid();
            p.Tracks = [.. p.Tracks.Select(t => t.With(track => { track.RailSystem = railSystem; track.IsTwoRailCompatible = isTwoRailCompatible; }))];
        });

    private static EndProfile TwoRail => Profile(RailSystem.TwoRail);
    private static EndProfile ThreeRail => Profile(RailSystem.ThreeRail);
    private static EndProfile TwoAndThreeRail => Profile(RailSystem.ThreeRail, isTwoRailCompatible: true);

    private static JointFitResult Fit(EndProfile a, EndProfile b, LayoutRails? rails = null) =>
        JointFitEvaluator.Evaluate(a, ProfileOrientation.Normal, null, b, ProfileOrientation.Normal, null, rails: rails);

    [TestMethod]
    public void TwoAndThreeRailIsAThreeRailTrackForTwoRailStock()
    {
        Assert.IsTrue(TwoAndThreeRail.Tracks[0].IsTwoAndThreeRail);
        Assert.IsFalse(ThreeRail.Tracks[0].IsTwoAndThreeRail);
        Assert.IsFalse(Profile(RailSystem.TwoRail, isTwoRailCompatible: true).Tracks[0].IsTwoAndThreeRail, "Only a three-rail track can be 2/3-rail.");
    }

    [TestMethod]
    public void TwoRailLayoutTakesTwoAndThreeRailOnlyWhenPermitted()
    {
        Assert.IsTrue(LayoutRails.Default.Allows(TwoRail));
        Assert.IsFalse(LayoutRails.Default.Allows(ThreeRail));
        Assert.IsFalse(LayoutRails.Default.Allows(TwoAndThreeRail));
        Assert.IsTrue(new LayoutRails(RailSystem.TwoRail, PermitsTwoRailCompatibleModules: true).Allows(TwoAndThreeRail));
        Assert.IsFalse(new LayoutRails(RailSystem.TwoRail, PermitsTwoRailCompatibleModules: true).Allows(ThreeRail));
    }

    [TestMethod]
    public void ThreeRailLayoutTakesThreeRailAndTwoAndThreeRail()
    {
        var rails = new LayoutRails(RailSystem.ThreeRail);
        Assert.IsTrue(rails.Allows(ThreeRail));
        Assert.IsTrue(rails.Allows(TwoAndThreeRail));
        Assert.IsFalse(rails.Allows(TwoRail));
    }

    [TestMethod]
    public void TwoAndThreeRailMeetsEitherRailSystem()
    {
        Assert.IsFalse(Fit(TwoAndThreeRail, TwoRail).Differences.HasFlag(FitDifferences.RailSystem));
        Assert.IsFalse(Fit(TwoAndThreeRail, ThreeRail).Differences.HasFlag(FitDifferences.RailSystem));
        Assert.AreEqual(JointFit.Incompatible, Fit(TwoRail, ThreeRail).Fit);
    }

    [TestMethod]
    public void JointIsIncompatibleWhenTheLayoutDoesntTakeAnEnd()
    {
        Assert.AreEqual(JointFit.Incompatible, Fit(TwoAndThreeRail, TwoRail, LayoutRails.Default).Fit);
        Assert.AreEqual(JointFit.Fits, Fit(TwoAndThreeRail, TwoRail, new LayoutRails(RailSystem.TwoRail, PermitsTwoRailCompatibleModules: true)).Fit);
        Assert.AreEqual(JointFit.Fits, Fit(TwoAndThreeRail, ThreeRail, new LayoutRails(RailSystem.ThreeRail)).Fit);
        Assert.AreEqual(JointFit.Incompatible, Fit(TwoRail, TwoRail, new LayoutRails(RailSystem.ThreeRail)).Fit);
    }

    // For symmetry and import, a 2/3-rail track isn't the same as a three-rail one.
    [TestMethod]
    public void TwoAndThreeRailDiffersFromThreeRailWhenComparedAsDrawn() =>
        Assert.AreEqual(FitDifferences.RailSystem, EndProfileComparison.CompareTracks(TwoAndThreeRail.Tracks, ThreeRail.Tracks, Precision));

    [TestMethod]
    public void TwoRailCompatibilityIsWrittenOnlyWhenTrue()
    {
        var json = DrawingFileSerializer.Serialize(TwoAndThreeRail);
        Assert.Contains("\"isTwoRailCompatible\": true", json);
        Assert.DoesNotContain("isTwoRailCompatible", DrawingFileSerializer.Serialize(ThreeRail));
        Assert.IsTrue(DrawingFileSerializer.DeserializeEndProfile(json).Tracks[0].IsTwoAndThreeRail);
    }

    [TestMethod]
    public void LayoutIsTwoRailUnlessStated()
    {
        var block = new LayoutDrawingContent().ToBlock();
        Assert.IsFalse(block.ContainsKey("railSystem"));
        Assert.IsFalse(block.ContainsKey("permitsTwoRailCompatibleModules"));
        var read = LayoutDrawingContent.FromBlock(block);
        Assert.AreEqual(LayoutRails.Default, read.Rails);
    }

    [TestMethod]
    public void LayoutRailSystemIsWrittenAndRead()
    {
        var layout = new LayoutDrawingContent { RailSystem = RailSystem.TwoRail, PermitsTwoRailCompatibleModules = true };
        var read = LayoutDrawingContent.FromBlock(JsonNode.Parse(layout.ToBlock().ToJsonString())!.AsObject());
        Assert.AreEqual(new LayoutRails(RailSystem.TwoRail, true), read.Rails);

        var threeRail = LayoutDrawingContent.FromBlock(new LayoutDrawingContent { RailSystem = RailSystem.ThreeRail }.ToBlock());
        Assert.AreEqual(RailSystem.ThreeRail, threeRail.RailSystem);
    }

    [TestMethod]
    public void PermittingTwoAndThreeRailOnlyMattersInATwoRailLayout() =>
        Assert.IsFalse(new LayoutDrawingContent { RailSystem = RailSystem.ThreeRail, PermitsTwoRailCompatibleModules = true }.Rails.PermitsTwoRailCompatibleModules);

    [TestMethod]
    public void UnknownLayoutRailSystemIsRefused()
    {
        var block = new LayoutDrawingContent().ToBlock();
        block["railSystem"] = "FourRail";
        Assert.ThrowsExactly<System.Text.Json.JsonException>(() => LayoutDrawingContent.FromBlock(block));
    }

    [TestMethod]
    public void ModulesThatDontSuitTheLayoutAreFound()
    {
        var twoRail = TwoRail;
        var both = TwoAndThreeRail;
        var layout = new LayoutDrawingContent { EndProfiles = [twoRail, both] };
        layout.Modules.Add(new PlacedModule { Id = 1, Module = ModuleWith(twoRail) });
        layout.Modules.Add(new PlacedModule { Id = 2, Module = ModuleWith(both) });

        var mismatch = layout.RailSystemMismatches().Single();
        Assert.AreEqual(2, mismatch.ModuleId);
        Assert.AreEqual(ExitPlace.Left, mismatch.Exit);
        Assert.AreEqual(both.Id, mismatch.EndProfile.Id);

        layout.PermitsTwoRailCompatibleModules = true;
        Assert.IsEmpty(layout.RailSystemMismatches());
        layout.RailSystem = RailSystem.ThreeRail;
        Assert.AreEqual(1, layout.RailSystemMismatches().Single().ModuleId);
    }

    private static Module ModuleWith(EndProfile profile) => new()
    {
        Name = "M",
        Drawing = new() { Exits = [new() { Label = "A", Direction = ExitSide.Left, EndProfile = new(profile.Id, profile.Designation), Pose = new(Point.Origin, Angle.Half) }] },
    };
}
