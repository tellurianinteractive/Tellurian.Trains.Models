using Tellurian.Trains.Models.Drawings.Components;
using Tellurian.Trains.Models.Drawings.Components.Tests;
using Views = Tellurian.Trains.Models.Drawings.Components;

namespace Tellurian.Trains.Models.Drawings.Tests;

/// <summary>
/// The end profiles' track positions that no drawn track joins: where the tracks drawn inside a module are to be joined,
/// e.g. on a station drawn without through tracks.
/// </summary>
[TestClass]
public sealed class OpenTrackPositionTests
{
    private static readonly Catalogue Catalogue = SampleCatalogue.Instance;

    private static Module Straight() => TestModules.SampleStraight();

    private static Module WithoutTracks() => Straight().With(m => m.Drawing = m.Drawing.With(d => d.TrackElements = []));

    private static int ProfileTracks(Module module) =>
        module.Drawing.Exits.Sum(e => Catalogue.FindEndProfile(e.EndProfile!.Id)!.Tracks.Count);

    [TestMethod]
    public void ThroughTracksLeaveNoOpenPositions() =>
        Assert.IsEmpty(ModuleGeometry.OpenTrackPositions(Straight().Drawing, Catalogue.FindEndProfile));

    [TestMethod]
    public void WithoutTracksEveryEndProfileTrackIsOpen()
    {
        var module = WithoutTracks();
        var open = ModuleGeometry.OpenTrackPositions(module.Drawing, Catalogue.FindEndProfile);

        Assert.HasCount(ProfileTracks(module), open);
        var exit = module.Drawing.Exits[0];
        CollectionAssert.AreEqual(ModuleGeometry.TrackPositions(exit, Catalogue.FindEndProfile(exit.EndProfile!.Id)!).ToArray(), open.Take(2).ToArray(),
            "At the end profile's track positions, heading out of the module.");
    }

    [TestMethod]
    public void UnknownEndProfileHasNoOpenPositions() =>
        Assert.IsEmpty(ModuleGeometry.OpenTrackPositions(WithoutTracks().Drawing, _ => null));

    [TestMethod]
    public async Task ModuleViewMarksTheOpenPositions()
    {
        var module = WithoutTracks();
        var html = await StaticRendering.RenderAsync<ModuleView>(new Dictionary<string, object?>
        {
            [nameof(Views.ModuleView.Module)] = module,
            [nameof(Views.ModuleView.EndProfiles)] = (Func<Guid, EndProfile?>)Catalogue.FindEndProfile,
        });

        Assert.AreEqual(ProfileTracks(module), System.Text.RegularExpressions.Regex.Matches(html, "class=\"md-open-track\"").Count);
    }

    [TestMethod]
    public void ThroughTracksHaveNoFreeEnds() =>
        Assert.IsEmpty(ModuleGeometry.FreeTrackEnds(Straight().Drawing, Catalogue.FindEndProfile), "Both ends are at exits.");

    // A 20 mm straight track from the first end profile track position into the module: its inner end is free.
    [TestMethod]
    public void InnerEndOfAStraightTrackFromTheEndIsFree()
    {
        var module = WithoutTracks();
        var exit = module.Drawing.Exits[0];
        var position = ModuleGeometry.TrackPositions(exit, Catalogue.FindEndProfile(exit.EndProfile!.Id)!)[0];
        var stub = new PathBuilder(position.Reversed()).Straight(20).Build();
        var drawing = module.Drawing.With(d => d.TrackElements = [new FlexTrack { Path = PathDrawing.From(stub) }]);

        var free = ModuleGeometry.FreeTrackEnds(drawing, Catalogue.FindEndProfile);

        Assert.HasCount(1, free);
        Assert.IsTrue(free[0].IsCloseTo(stub.End));
        Assert.IsFalse(ModuleGeometry.OpenTrackPositions(drawing, Catalogue.FindEndProfile).Any(p => p.Position.IsCloseTo(position.Position)), "That position is joined now.");
    }
}
