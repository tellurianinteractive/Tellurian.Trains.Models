using System.Text.Json.Nodes;

namespace Tellurian.Trains.Models.Drawings.Json.Tests;

[TestClass]
public sealed class ScrewHoleJsonTests
{
    private static readonly EndProfileImporter Importer = new();

    private static EndProfile Profile(params ScrewHole[] holes) => new()
    {
        Id = Guid.NewGuid(),
        Designation = "Test",
        Scale = "H0",
        ScrewHoles = [.. holes],
    };

    private static JsonArray WrittenHoles(EndProfile profile) =>
        JsonNode.Parse(DrawingFileSerializer.Serialize(profile))!["content"]!["screwHoles"]!.AsArray();

    [TestMethod]
    public void AMandatoryJointBoltHoleIsWrittenWithoutKindOrOptional()
    {
        var hole = WrittenHoles(Profile(new ScrewHole(new(100, -50), 8))).Single()!.AsObject();

        Assert.IsFalse(hole.ContainsKey("kind"));
        Assert.IsFalse(hole.ContainsKey("isOptional"));
    }

    [TestMethod]
    public void AnOptionalGuidePinHoleIsWrittenWithItsKindAndOptional()
    {
        var hole = WrittenHoles(Profile(new ScrewHole(new(100, -50), 6) { Kind = ScrewHoleKind.GuidePin, IsOptional = true })).Single()!;

        Assert.AreEqual("GuidePin", hole["kind"]!.GetValue<string>());
        Assert.IsTrue(hole["isOptional"]!.GetValue<bool>());
    }

    [TestMethod]
    public void KindAndOptionalAreReadBack()
    {
        var written = Profile(new ScrewHole(new(-100, -50), 8), new ScrewHole(new(100, -50), 6) { Kind = ScrewHoleKind.GuidePin, IsOptional = true });

        var read = Importer.Import(DrawingFileSerializer.Serialize(written)).Item;

        CollectionAssert.AreEqual(written.ScrewHoles, read.ScrewHoles);
    }

    [TestMethod]
    public void DowelsOfAnEarlierFileAreReadAsGuidePinHolesAndNotWritten()
    {
        var file = JsonNode.Parse(DrawingFileSerializer.Serialize(Profile(new ScrewHole(new(-100, -50), 8))))!.AsObject();
        file["content"]!["dowels"] = JsonNode.Parse("""[{ "center": { "x": 0, "y": -40 }, "diameter": 6 }]""");

        var read = Importer.Import(file.ToJsonString()).Item;

        Assert.HasCount(2, read.ScrewHoles);
        Assert.AreEqual(new ScrewHole(new(0, -40), 6) { Kind = ScrewHoleKind.GuidePin }, read.ScrewHoles[1]);
        Assert.IsNull(read.ExtensionData);
        Assert.DoesNotContain("dowels", DrawingFileSerializer.Serialize(read));
    }
}
