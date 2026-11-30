namespace Tellurian.Trains.Models.Drawings.Json.Tests;

/// <summary>Localities in a catalogue: written and read, merged on import without losing drawings, limited to a country.</summary>
[TestClass]
public sealed class CatalogueLocalityTests
{
    private static readonly Guid VenueId = new("8c1d7a52-4c1e-4a39-9a0b-6f2b0f0c1d01");

    private static CatalogueLocality Venue(LocalityDrawing? drawing = null, string? country = "SE") => new()
    {
        Id = VenueId,
        Name = "Folkets hus",
        Address = "Storgatan 1, 331 30 Värnamo",
        Country = country,
        Drawing = drawing,
        ExternalReferences = ExternalReferences.WithModuleRegistryId(null, ExternalReferences.LocalityId, 17),
    };

    private static LocalityDrawing Drawing(int revision) => LocalityDrawing.Rectangle("Folkets hus", 20000, 12000, VenueId).With(d => d.Revision = revision);

    private static Catalogue Read(string json)
    {
        var result = new CatalogueImporter().Import(json);
        Assert.IsTrue(result.IsSuccess, string.Join(", ", result.Messages.Select(m => m.Text)));
        return result.Item;
    }

    [TestMethod]
    public void LocalitiesWithAndWithoutADrawingAreWrittenAndReadBack()
    {
        var other = Venue() with { Id = Guid.NewGuid(), Name = "Medborgarhuset" };
        var catalogue = Catalogue.Empty with { Localities = [Venue(Drawing(2)), other] };

        var written = new CatalogueExporter().Write(catalogue, ExportOptions.Default);
        var read = Read(written);

        Assert.HasCount(2, read.Localities);
        var venue = read.FindLocality(VenueId)!;
        Assert.AreEqual("Storgatan 1, 331 30 Värnamo", venue.Address);
        Assert.AreEqual("SE", venue.Country);
        Assert.AreEqual(17, venue.ExternalReferences.ModuleRegistryId(ExternalReferences.LocalityId));
        Assert.AreEqual(2, venue.Drawing!.Revision);
        Assert.AreEqual(4, venue.Drawing.WallCount);
        Assert.IsFalse(read.FindLocality(other.Id)!.HasDrawing);
        Assert.AreEqual(written, new CatalogueExporter().Write(read, ExportOptions.Default));
    }

    [TestMethod]
    public void ACatalogueWithoutLocalitiesHasNone()
    {
        var written = new CatalogueExporter().Write(Catalogue.Empty, ExportOptions.Default);

        Assert.IsEmpty(Read(written).Localities);
    }

    [TestMethod]
    public void ImportingALocalityWithoutADrawingKeepsTheDrawing()
    {
        var current = Catalogue.Empty with { Localities = [Venue(Drawing(3)) with { Name = "Old name" }] };

        var merged = Catalogue.Merge(current, Catalogue.Empty with { Localities = [Venue()] });

        var venue = merged.Localities.Single();
        Assert.AreEqual("Folkets hus", venue.Name, "The imported locality's data.");
        Assert.AreEqual(3, venue.Drawing!.Revision, "The drawing is kept.");
    }

    [TestMethod]
    public void ImportingANewerDrawingReplacesTheDrawingAndAnOlderDoesNot()
    {
        var current = Catalogue.Empty with { Localities = [Venue(Drawing(3))] };

        Assert.AreEqual(4, Catalogue.Merge(current, Catalogue.Empty with { Localities = [Venue(Drawing(4))] }).Localities.Single().Drawing!.Revision);
        Assert.AreEqual(3, Catalogue.Merge(current, Catalogue.Empty with { Localities = [Venue(Drawing(2))] }).Localities.Single().Drawing!.Revision);
    }

    [TestMethod]
    public void ImportedLocalitiesComeAlongWithTheOtherEntries()
    {
        var file = new CatalogueExporter().Write(Catalogue.Empty with { Localities = [Venue()] }, ExportOptions.Default);
        var entries = EndProfileImport.Entries(DrawingImport.FromFiles([ImportSource.FromText("registry.catalogue.json", file)], EndProfileImport.Kinds).Files);

        var user = EndProfileImport.Apply(Catalogue.Empty, entries, []);

        Assert.AreEqual(VenueId, user.Localities.Single().Id);
    }

    [TestMethod]
    public void ANewDrawingHasTheLocalitysIdNameAddressAndReferences()
    {
        var drawing = Venue().NewDrawing(20000, 12000);

        Assert.AreEqual(VenueId, drawing.Id);
        Assert.AreEqual("Folkets hus", drawing.Name);
        Assert.AreEqual("Storgatan 1, 331 30 Värnamo", drawing.Address);
        Assert.AreEqual(17, ((IReadOnlyDictionary<string, System.Text.Json.JsonElement>?)drawing.ExternalReferences).ModuleRegistryId(ExternalReferences.LocalityId));
    }

    [TestMethod]
    public void SavingADrawingGivesItToItsLocality()
    {
        var catalogue = Catalogue.Empty with { Localities = [Venue()] };

        var saved = catalogue.With(Drawing(1));

        Assert.HasCount(1, saved.Localities);
        Assert.AreEqual(1, saved.FindLocality(VenueId)!.Drawing!.Revision);
        Assert.AreEqual(17, saved.FindLocality(VenueId)!.Drawing!.ExternalReferences.ModuleRegistryId(ExternalReferences.LocalityId), "The locality's references.");
    }

    [TestMethod]
    public void SavingADrawingOfAnotherLocalityAddsIt()
    {
        var drawing = LocalityDrawing.Rectangle("Club room", 8000, 5000);

        var saved = Catalogue.Empty.With(drawing);

        Assert.AreEqual("Club room", saved.FindLocality(drawing.Id)!.Name);
        Assert.IsNull(saved.FindLocality(drawing.Id)!.Country);
    }

    [TestMethod]
    public void LocalitiesInOtherCountriesAreNotChoices()
    {
        var danish = Venue() with { Id = Guid.NewGuid(), Country = "DK" };
        var unknown = Venue(country: null) with { Id = Guid.NewGuid() };
        var catalogue = Catalogue.Empty with { Localities = [Venue(), danish, unknown] };

        Assert.HasCount(2, catalogue.ForCountry("se").Localities);
        Assert.AreEqual(unknown.Id, catalogue.ForCountry(null).Localities.Single().Id);
    }
}
