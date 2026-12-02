using System.Text.Json.Nodes;

namespace Tellurian.Trains.Models.Drawings.Tests;

/// <summary>
/// The rail systems a module end is wired for (decision 22 of <c>CrossAppReview.md</c>), taken from older files' end
/// profiles when not stated, and the rail system of a layout: which ends it takes, how that decides the fit of joints, and
/// which modules don't suit it.
/// </summary>
[TestClass]
public sealed class RailSystemTests
{
    private static readonly RailSystem[] TwoRail = [RailSystem.TwoRail];
    private static readonly RailSystem[] ThreeRail = [RailSystem.ThreeRail];
    private static readonly RailSystem[] Both = [RailSystem.TwoRail, RailSystem.ThreeRail];

    private static EndProfile Profile(RailSystem railSystem = RailSystem.TwoRail, bool isTwoRailCompatible = false) =>
        TestProfiles.FremoSingle().With(p =>
        {
            p.Id = Guid.NewGuid();
            p.Tracks = [.. p.Tracks.Select(t => t.With(track => { track.RailSystem = railSystem; track.IsTwoRailCompatible = isTwoRailCompatible; }))];
        });

    private static ModuleExit Exit(EndProfile profile, params RailSystem[]? railSystems) => new()
    {
        Label = "A",
        Direction = ExitSide.Left,
        EndProfile = new(profile.Id, profile.Designation),
        Pose = new(Point.Origin, Angle.Half),
        RailSystems = railSystems is null ? null : [.. railSystems],
    };

    private static JointFitResult Fit(RailSystem[] a, RailSystem[] b, LayoutRails? rails = null)
    {
        var profile = Profile();
        return JointFitEvaluator.Evaluate(profile, ProfileOrientation.Normal, null, profile, ProfileOrientation.Normal, null, rails: rails, railSystemsA: a, railSystemsB: b);
    }

    [TestMethod]
    public void ExitStatesItsRailSystemsEachOnceTwoRailFirst()
    {
        var exit = Exit(Profile(RailSystem.ThreeRail), RailSystem.ThreeRail, RailSystem.TwoRail, RailSystem.ThreeRail);
        CollectionAssert.AreEqual(Both, exit.EffectiveRailSystems(Profile(RailSystem.ThreeRail)).ToArray());
    }

    [TestMethod]
    public void StatedRailSystemsWinOverTheEndProfiles()
    {
        var threeRailProfile = Profile(RailSystem.ThreeRail);
        CollectionAssert.AreEqual(TwoRail, Exit(threeRailProfile, RailSystem.TwoRail).EffectiveRailSystems(threeRailProfile).ToArray());
    }

    [TestMethod]
    public void OlderExitTakesItsRailSystemsFromTheEndProfile()
    {
        CollectionAssert.AreEqual(TwoRail, Exit(Profile(), null).EffectiveRailSystems(Profile()).ToArray());
        CollectionAssert.AreEqual(ThreeRail, Exit(Profile(), null).EffectiveRailSystems(Profile(RailSystem.ThreeRail)).ToArray());
        CollectionAssert.AreEqual(Both, Exit(Profile(), null).EffectiveRailSystems(Profile(RailSystem.ThreeRail, isTwoRailCompatible: true)).ToArray());
        Assert.IsEmpty(Exit(Profile(), null).EffectiveRailSystems(null));
    }

    [TestMethod]
    public void EmptyRailSystemsAreTakenFromTheEndProfile() =>
        CollectionAssert.AreEqual(ThreeRail, Exit(Profile(), []).EffectiveRailSystems(Profile(RailSystem.ThreeRail)).ToArray());

    [TestMethod]
    public void CopyHasItsOwnRailSystems()
    {
        var exit = Exit(Profile(), RailSystem.TwoRail);
        var copy = exit.Copy();
        copy.RailSystems!.Add(RailSystem.ThreeRail);
        CollectionAssert.AreEqual(TwoRail, exit.RailSystems);
    }

    [TestMethod]
    public void TwoRailLayoutTakesEndsWiredForBothOnlyWhenPermitted()
    {
        Assert.IsTrue(LayoutRails.Default.Allows(TwoRail));
        Assert.IsFalse(LayoutRails.Default.Allows(ThreeRail));
        Assert.IsFalse(LayoutRails.Default.Allows(Both));
        var permitting = new LayoutRails(RailSystem.TwoRail, PermitsTwoRailCompatibleModules: true);
        Assert.IsTrue(permitting.Allows(Both));
        Assert.IsFalse(permitting.Allows(ThreeRail));
    }

    [TestMethod]
    public void ThreeRailLayoutTakesEndsWiredForThreeRail()
    {
        var rails = new LayoutRails(RailSystem.ThreeRail);
        Assert.IsTrue(rails.Allows(ThreeRail));
        Assert.IsTrue(rails.Allows(Both));
        Assert.IsFalse(rails.Allows(TwoRail));
    }

    [TestMethod]
    public void EndWithUnknownRailSystemsIsTaken()
    {
        Assert.IsTrue(LayoutRails.Default.Allows([]));
        Assert.IsTrue(new LayoutRails(RailSystem.ThreeRail).Allows([]));
    }

    [TestMethod]
    public void EndsCanBeJoinedWhenTheyShareARailSystem()
    {
        Assert.IsTrue(LayoutRails.CanJoin(Both, TwoRail));
        Assert.IsTrue(LayoutRails.CanJoin(Both, ThreeRail));
        Assert.IsFalse(LayoutRails.CanJoin(TwoRail, ThreeRail));
        Assert.IsTrue(LayoutRails.CanJoin([], ThreeRail));
    }

    [TestMethod]
    public void SameEndProfileWiredDifferentlyDoesntFit()
    {
        Assert.AreEqual(JointFit.Incompatible, Fit(TwoRail, ThreeRail).Fit);
        Assert.AreEqual(FitDifferences.RailSystem, Fit(TwoRail, ThreeRail).Differences & FitDifferences.Tracks);
        Assert.AreEqual(JointFit.Fits, Fit(Both, ThreeRail).Fit);
        Assert.AreEqual(JointFit.Fits, Fit(Both, TwoRail).Fit);
    }

    [TestMethod]
    public void JointIsIncompatibleWhenTheLayoutDoesntTakeAnEnd()
    {
        Assert.AreEqual(JointFit.Incompatible, Fit(Both, TwoRail, LayoutRails.Default).Fit);
        Assert.AreEqual(JointFit.Fits, Fit(Both, TwoRail, new LayoutRails(RailSystem.TwoRail, PermitsTwoRailCompatibleModules: true)).Fit);
        Assert.AreEqual(JointFit.Fits, Fit(Both, ThreeRail, new LayoutRails(RailSystem.ThreeRail)).Fit);
        Assert.AreEqual(JointFit.Incompatible, Fit(TwoRail, TwoRail, new LayoutRails(RailSystem.ThreeRail)).Fit);
    }

    [TestMethod]
    public void RailSystemsNotGivenArentChecked()
    {
        var profile = Profile();
        var result = JointFitEvaluator.Evaluate(profile, ProfileOrientation.Normal, null, profile, ProfileOrientation.Normal, null, rails: new LayoutRails(RailSystem.ThreeRail));
        Assert.AreEqual(JointFit.Fits, result.Fit);
    }

    [TestMethod]
    public void EndProfilesThatDifferOnlyInRailSystemAreTheSameGeometry() =>
        Assert.AreEqual(FitDifferences.None, EndProfileComparison.CompareTracks(Profile(RailSystem.ThreeRail, isTwoRailCompatible: true).Tracks, Profile().Tracks, Precision));

    [TestMethod]
    public void OlderEndProfilesRailSystemIsStillRead()
    {
        var json = DrawingFileSerializer.Serialize(Profile(RailSystem.ThreeRail, isTwoRailCompatible: true));
        Assert.Contains("\"isTwoRailCompatible\": true", json);
        Assert.DoesNotContain("isTwoRailCompatible", DrawingFileSerializer.Serialize(Profile(RailSystem.ThreeRail)));
        var track = DrawingFileSerializer.DeserializeEndProfile(json).Tracks[0];
        Assert.AreEqual((RailSystem.ThreeRail, true), (track.RailSystem, track.IsTwoRailCompatible));
    }

    [TestMethod]
    public void ExitRailSystemsAreWrittenAndRead()
    {
        var profile = Profile();
        var module = ModuleWith(profile, RailSystem.TwoRail, RailSystem.ThreeRail);
        var json = DrawingFileSerializer.Serialize(ModuleFileContent.Create(module, id => id == profile.Id ? profile : null));
        Assert.Contains("\"railSystems\"", json);
        var read = DrawingFileSerializer.DeserializeModule(json).Module.Drawing.Exits[0];
        CollectionAssert.AreEqual(Both, read.RailSystems);
    }

    [TestMethod]
    public void ExitWithoutRailSystemsWritesNone()
    {
        var profile = Profile();
        var json = DrawingFileSerializer.Serialize(ModuleFileContent.Create(ModuleWith(profile, null), id => id == profile.Id ? profile : null));
        Assert.DoesNotContain("\"railSystems\"", json);
        Assert.IsNull(DrawingFileSerializer.DeserializeModule(json).Module.Drawing.Exits[0].RailSystems);
    }

    [TestMethod]
    public void ModuleIsWiredForWhatItsExitsAre()
    {
        var profile = Profile(RailSystem.ThreeRail);
        var drawing = new ModuleDrawing { Exits = [Exit(profile, RailSystem.TwoRail), Exit(profile, null)] };
        CollectionAssert.AreEqual(Both, drawing.RailSystems(id => id == profile.Id ? profile : null).ToArray());
        Assert.IsEmpty(new ModuleDrawing { Exits = [Exit(profile, null)] }.RailSystems(_ => null));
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
    public void PermittingEndsWiredForBothOnlyMattersInATwoRailLayout() =>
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
        var profile = Profile();
        var layout = new LayoutDrawingContent { EndProfiles = [profile] };
        layout.Modules.Add(new PlacedModule { Id = 1, Module = ModuleWith(profile, RailSystem.TwoRail) });
        layout.Modules.Add(new PlacedModule { Id = 2, Module = ModuleWith(profile, RailSystem.TwoRail, RailSystem.ThreeRail) });

        var mismatch = layout.RailSystemMismatches().Single();
        Assert.AreEqual(2, mismatch.ModuleId);
        Assert.AreEqual(ExitPlace.Left, mismatch.Exit);
        Assert.AreEqual(profile.Id, mismatch.EndProfile.Id);
        CollectionAssert.AreEqual(Both, mismatch.RailSystems.ToArray());

        layout.PermitsTwoRailCompatibleModules = true;
        Assert.IsEmpty(layout.RailSystemMismatches());
        layout.RailSystem = RailSystem.ThreeRail;
        Assert.AreEqual(1, layout.RailSystemMismatches().Single().ModuleId);
    }

    [TestMethod]
    public void OlderModulesAreCheckedByTheirEndProfiles()
    {
        var threeRail = Profile(RailSystem.ThreeRail);
        var layout = new LayoutDrawingContent { EndProfiles = [threeRail] };
        layout.Modules.Add(new PlacedModule { Id = 1, Module = ModuleWith(threeRail, null) });
        Assert.AreEqual(1, layout.RailSystemMismatches().Single().ModuleId);
    }

    private static Module ModuleWith(EndProfile profile, params RailSystem[]? railSystems) => new()
    {
        Name = "M",
        Drawing = new() { Exits = [Exit(profile, railSystems)] },
    };
}
