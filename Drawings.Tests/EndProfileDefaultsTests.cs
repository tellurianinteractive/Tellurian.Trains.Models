using Tellurian.Trains.Models.Drawings.Tests;

namespace Tellurian.Trains.Models.Drawings.Tests;

[TestClass]
public sealed class EndProfileDefaultsTests
{
    private static EndProfile B96 => SampleCatalogue.Instance.FindEndProfile("FREMO-H0-B96", "H0")!;

    /// <summary>A copy of <paramref name="profile"/> with its own id, as another end profile with the same width and tracks.</summary>
    private static EndProfile Alike(EndProfile profile, bool isDefault) => profile.With(p =>
    {
        p.Id = Guid.NewGuid();
        p.Designation = $"{profile.Designation}-{p.Id:N}";
        p.IsDefault = isDefault;
    });

    [TestMethod]
    public void TheKeyIsTheScaleTheWholePlateWidthAndTheNumberOfTracks()
    {
        var key = EndProfileDefaults.Key(B96)!;

        Assert.AreEqual("H0", key.Scale);
        Assert.AreEqual((int)Math.Round(EndProfileAnalysis.PlateWidth(B96)), key.Width);
        Assert.AreEqual(B96.Tracks.Count, key.Tracks);
    }

    [TestMethod]
    public void AnEndProfileWithoutADrawingHasNoKey() =>
        Assert.IsNull(EndProfileDefaults.Key(new EndProfile { Id = Guid.NewGuid(), Designation = "X", Scale = "H0" }));

    [TestMethod]
    public void TwoDefaultsWithTheSameWidthAndTracksConflict()
    {
        var first = Alike(B96, isDefault: true);
        var second = Alike(B96, isDefault: true);

        var conflicts = EndProfileDefaults.Conflicts([first, second, Alike(B96, isDefault: false)]);

        Assert.HasCount(1, conflicts);
        CollectionAssert.AreEquivalent(new[] { first, second }, conflicts[0].ToList());
    }

    [TestMethod]
    public void DefaultsOfAnotherScaleDontConflict() =>
        Assert.IsEmpty(EndProfileDefaults.Conflicts([Alike(B96, isDefault: true), Alike(B96, isDefault: true).With(p => p.Scale = "N")]));

    [TestMethod]
    public void TheOnlyEndProfileIsChosen()
    {
        var only = Alike(B96, isDefault: false);

        Assert.AreSame(only, EndProfileDefaults.Choose([only, only]));
    }

    [TestMethod]
    public void OfSeveralTheDefaultIsChosen()
    {
        var chosen = Alike(B96, isDefault: true);

        Assert.AreSame(chosen, EndProfileDefaults.Choose([Alike(B96, isDefault: false), chosen, Alike(B96, isDefault: false)]));
    }

    [TestMethod]
    public void OfSeveralWithoutOneDefaultNoneIsChosen()
    {
        Assert.IsNull(EndProfileDefaults.Choose([Alike(B96, isDefault: false), Alike(B96, isDefault: false)]));
        Assert.IsNull(EndProfileDefaults.Choose([Alike(B96, isDefault: true), Alike(B96, isDefault: true)]));
        Assert.IsNull(EndProfileDefaults.Choose([]));
    }

    [TestMethod]
    public void ACatalogueHasOneDefaultPerScaleWidthAndTracks()
    {
        var existing = Alike(B96, isDefault: true);
        var catalogue = new Catalogue { EndProfiles = [existing] };

        var problems = CatalogueValidation.Validate(Alike(B96, isDefault: true), catalogue);

        Assert.AreEqual(CatalogueProblemCode.DefaultEndProfileInUse, problems.Single().Code);
        Assert.IsEmpty(CatalogueValidation.Validate(existing, catalogue));
        Assert.IsEmpty(CatalogueValidation.Validate(Alike(B96, isDefault: false), catalogue));
    }

    [TestMethod]
    public void IsDefaultIsWrittenOnlyWhenTrue()
    {
        var plain = DrawingFileSerializer.Serialize(Alike(B96, isDefault: false));
        var marked = DrawingFileSerializer.Serialize(Alike(B96, isDefault: true));

        Assert.DoesNotContain("isDefault", plain);
        StringAssert.Contains(marked, "\"isDefault\": true");
        Assert.IsTrue(DrawingFileSerializer.DeserializeEndProfile(marked).IsDefault);
    }
}
