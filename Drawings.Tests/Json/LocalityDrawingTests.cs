using System.Text.Json.Nodes;
using Tellurian.Trains.Models.Layouts;
using Tellurian.Trains.Models.Layouts.Json;

namespace Tellurian.Trains.Models.Drawings.Json.Tests;

/// <summary>Module Draw's locality drawing files read in every earlier shape and written in today's (decision 10: ids as whole numbers).</summary>
[TestClass]
public sealed class LocalityDrawingTests
{
    private static readonly LocalityDrawingExporter Exporter = new();

    private static string TestFile(string name) => File.ReadAllText(Path.Combine("TestData", name)).ReplaceLineEndings("\n");

    private static LocalityDrawing Read(string json)
    {
        var result = new LocalityDrawingImporter().Import(json);
        Assert.IsTrue(result.IsSuccess, string.Join(", ", result.Messages.Select(m => m.Text)));
        return result.Item;
    }

    [TestMethod]
    [DataRow("club-hall.v1.hall.json")]
    [DataRow("club-hall.draft.hall.json")]
    public void ObstaclesDoorsAndZonesGetWholeNumbersAsIds(string name)
    {
        Assert.Contains("-", (string)JsonNode.Parse(TestFile(name))!["content"]!["obstacles"]![0]!["id"]!, "The test needs GUIDs as ids.");

        var locality = Read(TestFile(name));

        Assert.AreEqual("Club hall", locality.Name);
        CollectionAssert.AreEqual(new[] { 1, 2, 3 }, locality.Obstacles.Select(o => o.Id).ToArray());
        CollectionAssert.AreEqual(new[] { 1, 2 }, locality.Doors.Select(d => d.Id).ToArray());
        CollectionAssert.AreEqual(new[] { 1 }, locality.NoGoZones.Select(z => z.Id).ToArray());
        Assert.AreEqual(ObstacleKind.Furniture, locality.Obstacles[2].Kind);
        Assert.AreEqual(DoorKind.EmergencyExit, locality.Doors[1].Kind);
        Assert.IsTrue(locality.Obstacles.All(o => o.ExtensionData is null));
    }

    [TestMethod]
    public void AWrittenLocalityDrawingHasTodaysShapeAndReadsBackTheSame()
    {
        var written = Exporter.Write(Read(TestFile("club-hall.v1.hall.json")), ExportOptions.Default);

        var file = JsonNode.Parse(written)!;
        Assert.AreEqual("Hall", (string)file["kind"]!);
        Assert.AreEqual(DrawingFileFormat.CurrentSchemaVersion(DrawingFileKind.Locality), (int)file["schemaVersion"]!);
        Assert.AreEqual(1, (int)file["content"]!["obstacles"]![0]!["id"]!);
        Assert.AreEqual("EmergencyExit", (string)file["content"]!["doors"]![1]!["kind"]!);
        Assert.AreEqual(written, Exporter.Write(Read(written), ExportOptions.Default), "Today's shape reads and writes unchanged.");
    }

    [TestMethod]
    public void ObstacleIdsAreMappedForTheLayoutDrawingsThatReferToThem()
    {
        var locality = JsonNode.Parse(TestFile("club-hall.v1.hall.json"))!["content"]!;
        var second = (string)locality["obstacles"]![1]!["id"]!;

        var ids = DrawingMigrations.LocalityDrawingToVersion2(locality);

        Assert.AreEqual(2, ids[second]);
        Assert.IsEmpty(DrawingMigrations.LocalityDrawingToVersion2(locality), "The step leaves a migrated locality as it is.");
    }

    [TestMethod]
    public void WholeNumberIdsAreKeptAndTheOthersNumberedOn()
    {
        var locality = new JsonObject
        {
            ["doors"] = new JsonArray(new JsonObject { ["id"] = 4 }, new JsonObject { ["id"] = "x" }, new JsonObject { ["id"] = 4 }, new JsonObject()),
        };

        DrawingMigrations.LocalityDrawingToVersion2(locality);

        CollectionAssert.AreEqual(new[] { 4, 5, 6, 7 }, locality["doors"]!.AsArray().Select(d => (int)d!["id"]!).ToArray());
    }

    [TestMethod]
    public void ARevisionCountsUpAndRecordsWhoRevisedIt()
    {
        var locality = Read(TestFile("club-hall.v1.hall.json"));
        var options = new ExportOptions(IsRevision: true, RevisedBy: "Stefan", Date: new DateOnly(2026, 11, 21));

        var revision = locality.Revision;

        var revised = Exporter.Revise(locality, options);

        Assert.AreEqual(revision + 1, revised.Revision);
        Assert.AreEqual("Stefan", revised.RevisionLog[0].Name);
        Assert.AreEqual(revision, locality.Revision, "The locality given is not changed.");
        Assert.AreSame(locality, Exporter.Revise(locality, ExportOptions.Default), "A write that isn't a revision writes the locality as it is.");
    }

    [TestMethod]
    public void OnlyLocalityDrawingFilesCanBeImported()
    {
        var importer = new LocalityDrawingImporter();
        Assert.IsTrue(importer.CanImport("x.json", System.Text.Encoding.UTF8.GetBytes(TestFile("club-hall.draft.hall.json"))));
        Assert.IsFalse(importer.CanImport("x.json", """{ "format": "tellurian-drawing", "kind": "HallPlan" }"""u8));
        Assert.AreEqual(FileErrorCode.WrongKind, importer.Import("""{ "format": "tellurian-drawing", "kind": "EndProfile", "schemaVersion": 2, "content": {} }""").Messages.Single().Code);
    }
}
