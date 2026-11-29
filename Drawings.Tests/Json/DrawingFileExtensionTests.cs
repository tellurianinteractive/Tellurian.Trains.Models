using System.Text.Json.Nodes;

namespace Tellurian.Trains.Models.Drawings.Json.Tests;

/// <summary>
/// The file names of drawing files (owner's decision 2026-11-29): locality and layout drawings are written with the new
/// extensions <c>.locality.json</c> and <c>.layoutdrawing.json</c>, and files with the earlier <c>.hall.json</c> and
/// <c>.hallplan.json</c>, or the legacy <c>.tdhall</c> and <c>.tdhallplan</c>, are still opened. The kind inside the
/// files is unchanged.
/// </summary>
[TestClass]
public sealed class DrawingFileExtensionTests
{
    private static string TestFile(string name) => File.ReadAllText(Path.Combine("TestData", name)).ReplaceLineEndings("\n");

    [TestMethod]
    [DataRow(DrawingFileKind.EndProfile, ".endprofile.json", null, ".tdendprofile")]
    [DataRow(DrawingFileKind.Module, ".module.json", null, ".tdmodule")]
    [DataRow(DrawingFileKind.Locality, ".locality.json", ".hall.json", ".tdhall")]
    [DataRow(DrawingFileKind.Layout, ".layoutdrawing.json", ".hallplan.json", ".tdhallplan")]
    [DataRow(DrawingFileKind.Catalogue, ".catalogue.json", null, ".tdcatalogue")]
    public void EveryExtensionSaysItsKind(DrawingFileKind kind, string extension, string? former, string legacy)
    {
        Assert.AreEqual(extension, DrawingFileFormat.Extension(kind));
        Assert.AreEqual(former, DrawingFileFormat.FormerExtension(kind));
        Assert.AreEqual(legacy, DrawingFileFormat.LegacyExtension(kind));
        Assert.AreEqual(kind, DrawingFileFormat.KindOf($"Club meeting{extension}"));
        Assert.AreEqual(kind, DrawingFileFormat.KindOf(extension[1..].ToUpperInvariant()));
        if (former is not null) Assert.AreEqual(kind, DrawingFileFormat.KindOf($"Club meeting{former.ToUpperInvariant()}"));
        Assert.AreEqual(kind, DrawingFileFormat.KindOf($"old{legacy}"));
        Assert.IsTrue(DrawingFileFormat.MayBeDrawingFile($"old{legacy}"));
    }

    [TestMethod]
    [DataRow("club.hall.json", DrawingFileKind.Locality, "club.locality.json")]
    [DataRow("club.HALL.JSON", DrawingFileKind.Locality, "club.locality.json")]
    [DataRow("club.tdhall", DrawingFileKind.Locality, "club.locality.json")]
    [DataRow("club.locality.json", DrawingFileKind.Locality, "club.locality.json")]
    [DataRow("meeting.hallplan.json", DrawingFileKind.Layout, "meeting.layoutdrawing.json")]
    [DataRow("meeting.HallPlan.json", DrawingFileKind.Layout, "meeting.layoutdrawing.json")]
    [DataRow("meeting.tdhallplan", DrawingFileKind.Layout, "meeting.layoutdrawing.json")]
    [DataRow("meeting.layoutdrawing.json", DrawingFileKind.Layout, "meeting.layoutdrawing.json")]
    [DataRow("station.tdmodule", DrawingFileKind.Module, "station.module.json")]
    [DataRow("station.module.json", DrawingFileKind.Module, "station.module.json")]
    [DataRow("mine.json", DrawingFileKind.Locality, "mine.json")]
    public void AFileOpenedUnderAnOldNameIsSavedUnderTheCurrentOne(string fileName, DrawingFileKind kind, string expected)
    {
        Assert.AreEqual(expected, DrawingFileFormat.WithCurrentExtension(fileName, kind));
    }

    [TestMethod]
    public void TheKindsKeepTheirValuesInTheFiles()
    {
        Assert.AreEqual("Hall", DrawingFileFormat.KindValue(DrawingFileKind.Locality));
        Assert.AreEqual("HallPlan", DrawingFileFormat.KindValue(DrawingFileKind.Layout));
        Assert.AreEqual("Module", DrawingFileFormat.KindValue(DrawingFileKind.Module));
        Assert.AreEqual(DrawingFileKind.Locality, DrawingFileFormat.KindOfValue("hall"));
        Assert.AreEqual(DrawingFileKind.Layout, DrawingFileFormat.KindOfValue("HallPlan"));
        Assert.IsNull(DrawingFileFormat.KindOfValue("Locality"), "The names in the code are not written in files.");
        Assert.AreEqual(LayoutDrawingFile.Kind, DrawingFileFormat.KindValue(DrawingFileKind.Layout));
    }

    [TestMethod]
    public void TheSchemasKeepTheirPublishedFileNames()
    {
        Assert.AreEqual("hall.v2.json", DrawingFileSchema.FileName(DrawingFileKind.Locality));
        Assert.AreEqual("hallplan.v3.json", DrawingFileSchema.FileName(DrawingFileKind.Layout));
    }

    [TestMethod]
    public void ALocalityDrawingSavedWithTheNewExtensionReadsBack()
    {
        var locality = LocalityDrawing.Rectangle("Club hall", 12000, 8000, Guid.Parse("10000000-0000-0000-0000-000000000001"));
        var json = DrawingFileSerializer.Serialize(locality, "1.0.0");

        var read = SaveAndOpen(json, DrawingFileKind.Locality, DrawingFileSerializer.DeserializeLocalityDrawing);

        Assert.AreEqual("Hall", (string)JsonNode.Parse(json)!["kind"]!);
        Assert.AreEqual(locality.Id, read.Id);
        Assert.AreEqual(json, DrawingFileSerializer.Serialize(read, "1.0.0"));
    }

    [TestMethod]
    public void ALayoutDrawingSavedWithTheNewExtensionReadsBack()
    {
        var drawing = new LayoutDrawing
        {
            Id = Guid.Parse("20000000-0000-0000-0000-000000000002"),
            Name = "Club meeting",
            Locality = LocalityDrawing.Rectangle("Club hall", 12000, 8000, Guid.Parse("10000000-0000-0000-0000-000000000001")),
            Layout = new(),
        };
        var json = DrawingFileSerializer.Serialize(drawing, "1.0.0");

        var read = SaveAndOpen(json, DrawingFileKind.Layout, DrawingFileSerializer.DeserializeLayoutDrawing);

        var file = JsonNode.Parse(json)!;
        Assert.AreEqual("HallPlan", (string)file["kind"]!);
        Assert.IsNotNull(file["content"]!["hall"], "The locality drawing is written as hall, as before.");
        Assert.AreEqual(drawing.Locality.Id, read.Locality.Id);
        Assert.AreEqual(json, DrawingFileSerializer.Serialize(read, "1.0.0"));
    }

    [TestMethod]
    [DataRow("club-hall.v1.hall.json")]
    [DataRow("club-hall.draft.hall.json")]
    public void ALocalityDrawingWithTheFormerExtensionStillOpens(string name)
    {
        Assert.AreEqual(DrawingFileKind.Locality, DrawingFileFormat.KindOf(name));
        Assert.AreEqual("Club hall", DrawingFileSerializer.DeserializeLocalityDrawing(TestFile(name)).Name);
    }

    [TestMethod]
    public void AFileWithALegacyExtensionStillOpens()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}{DrawingFileFormat.LegacyExtension(DrawingFileKind.Locality)}");
        try
        {
            File.WriteAllText(path, TestFile("club-hall.v1.hall.json"));
            Assert.AreEqual(DrawingFileKind.Locality, DrawingFileFormat.KindOf(path));
            Assert.IsTrue(new LocalityDrawingImporter().FileExtensions.Contains(DrawingFileFormat.LegacyExtension(DrawingFileKind.Locality)));
            Assert.AreEqual("Club hall", DrawingFileSerializer.DeserializeLocalityDrawing(File.ReadAllText(path)).Name);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestMethod]
    public void TheExportersSuggestTheNewExtensions()
    {
        Assert.AreEqual(".locality.json", new LocalityDrawingExporter().FileExtension);
        Assert.AreEqual(".layoutdrawing.json", new LayoutDrawingExporter().FileExtension);
    }

    [TestMethod]
    public void AMissingMigrationIsInvalidContent()
    {
        // No version of Module Draw made a layout drawing before schema version 2, so there is no migration from 1.
        const string json = """{ "format": "tellurian-drawing", "kind": "HallPlan", "schemaVersion": 1, "content": {} }""";
        Assert.AreEqual(FileErrorCode.MigrationMissing, new LayoutDrawingImporter().Import(json).Messages.Single().Code);

        var exception = Assert.ThrowsExactly<DrawingFileException>(() => DrawingFileSerializer.DeserializeLayoutDrawing(json));

        Assert.AreEqual(DrawingFileError.InvalidContent, exception.Error);
    }

    private static T SaveAndOpen<T>(string json, DrawingFileKind kind, Func<Stream, T> read)
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}{DrawingFileFormat.Extension(kind)}");
        try
        {
            File.WriteAllText(path, json);
            Assert.AreEqual(kind, DrawingFileFormat.KindOf(path));
            using var stream = File.OpenRead(path);
            Assert.AreEqual(kind, DrawingFileSerializer.ReadHeader(stream).Kind);
            stream.Position = 0;
            return read(stream);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
