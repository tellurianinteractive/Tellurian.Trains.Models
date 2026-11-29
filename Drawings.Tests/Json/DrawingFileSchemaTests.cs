using System.Text.Json.Nodes;
using Tellurian.Trains.Models.Drawings.Tests;

namespace Tellurian.Trains.Models.Drawings.Json.Tests;

/// <summary>
/// The schemas and examples in <c>schemas/</c> of Module Draw's repository are public contracts (EX-7); copies of the
/// current ones are in <c>Json/Schemas</c> and <c>Json/Examples</c>. A deliberate change to a schema is published there,
/// logged in its <c>schemas/CHANGELOG.md</c>, and copied here.
/// </summary>
[TestClass]
public sealed class DrawingFileSchemaTests
{
    private static string ModuleJson(Module module) => DrawingFileSerializer.Serialize(ModuleFileContent.Create(module, TestCatalogue.Lookup));

    [TestMethod]
    public void PublishedSchemasAreUpToDate()
    {
        foreach (var kind in DrawingFileSchema.Kinds)
        {
            var path = Path.Combine("Schemas", DrawingFileSchema.FileName(kind));
            Assert.IsTrue(File.Exists(path), $"{path} is missing: copy it from schemas/ in Module Draw's repository.");
            Assert.IsTrue(JsonNode.DeepEquals(DrawingFileSchema.Create(kind), JsonNode.Parse(File.ReadAllText(path))),
                $"The {kind} schema has changed. Check that the change is backward compatible (EX-7), publish it in schemas/ of Module Draw's repository, log it in schemas/CHANGELOG.md and copy it here.");
        }
    }

    [TestMethod]
    public void SchemaVersionIsInTheFileName() =>
        Assert.AreEqual("module.v3.json", DrawingFileSchema.FileName(DrawingFileKind.Module));

    [TestMethod]
    public void EveryKindHasASchema() =>
        CollectionAssert.AreEquivalent(Enum.GetValues<DrawingFileKind>(), DrawingFileSchema.Kinds.ToArray());

    [TestMethod]
    public void EndProfileFilesMatchTheSchema()
    {
        SchemaValidator.AssertValid(DrawingFileKind.EndProfile, DrawingFileSerializer.Serialize(TestProfiles.FremoSingle()));
        SchemaValidator.AssertValid(DrawingFileKind.EndProfile, DrawingFileSerializer.Serialize(TestProfiles.Asymmetric().With(edited => { edited.Source = new() { Title = "T" }; })));
    }

    [TestMethod]
    public void ModuleFilesMatchTheSchema()
    {
        foreach (var module in new[] { TestModules.Straight(), TestModules.Curve(), TestModules.Terminus(), TestModules.Station(), TestModules.Junction(), TestModules.Transition(), TestModules.WithEverything() })
            SchemaValidator.AssertValid(DrawingFileKind.Module, ModuleJson(module));
    }

    [TestMethod]
    public void CatalogueFilesMatchTheSchema() =>
        SchemaValidator.AssertValid(DrawingFileKind.Catalogue, DrawingFileSerializer.Serialize(TestCatalogue.Instance));

    [TestMethod]
    public void LocalityDrawingFilesMatchTheSchema()
    {
        SchemaValidator.AssertValid(DrawingFileKind.Locality, DrawingFileSerializer.Serialize(TestLocalities.Club()));
        SchemaValidator.AssertValid(DrawingFileKind.Locality, DrawingFileSerializer.Serialize(LocalityDrawing.Rectangle("Empty", 10000, 6000)));
    }

    [TestMethod]
    public void LayoutDrawingFilesMatchTheSchema() =>
        SchemaValidator.AssertValid(DrawingFileKind.Layout, DrawingFileSerializer.Serialize(TestLocalities.Plan()));

    [TestMethod]
    public void SchemaRejectsInvalidFiles()
    {
        var valid = JsonNode.Parse(DrawingFileSerializer.Serialize(TestProfiles.FremoSingle()))!;

        var missingDesignation = valid.DeepClone();
        missingDesignation["content"]!.AsObject().Remove("designation");
        Assert.IsFalse(SchemaValidator.IsValid(DrawingFileKind.EndProfile, missingDesignation.ToJsonString()));

        var wrongKind = valid.DeepClone();
        wrongKind["kind"] = "module";
        Assert.IsFalse(SchemaValidator.IsValid(DrawingFileKind.EndProfile, wrongKind.ToJsonString()));

        var wrongEnum = valid.DeepClone();
        Assert.AreEqual("TwoRail", (string)wrongEnum["content"]!["tracks"]![0]!["railSystem"]!);
        // Enum values are written as in the code. The camelCase of earlier files is read, but isn't what version 2 writes.
        wrongEnum["content"]!["tracks"]![0]!["railSystem"] = "twoRail";
        Assert.IsFalse(SchemaValidator.IsValid(DrawingFileKind.EndProfile, wrongEnum.ToJsonString()));

        var newerVersion = valid.DeepClone();
        newerVersion["schemaVersion"] = DrawingFileFormat.CurrentSchemaVersion(DrawingFileKind.EndProfile) + 1;
        Assert.IsFalse(SchemaValidator.IsValid(DrawingFileKind.EndProfile, newerVersion.ToJsonString()));

        var badStep = JsonNode.Parse(ModuleJson(TestModules.Straight()))!;
        badStep["content"]!["module"]!["drawing"]!["mainPath"]!["steps"]![0]!["type"] = "spline";
        Assert.IsFalse(SchemaValidator.IsValid(DrawingFileKind.Module, badStep.ToJsonString()));
    }

    [TestMethod]
    public void ExamplesMatchTheSchemasAndCanBeRead()
    {
        var files = Directory.Exists("Examples") ? Directory.GetFiles("Examples") : [];
        Assert.IsNotEmpty(files, "There are no examples: copy them from schemas/examples/ in Module Draw's repository.");
        foreach (var file in files)
        {
            var kind = DrawingFileFormat.KindOf(Path.GetFileName(file));
            Assert.IsNotNull(kind, $"{Path.GetFileName(file)} has an unknown extension.");
            Assert.IsTrue(file.EndsWith(DrawingFileFormat.FormerExtension(kind.Value) ?? DrawingFileFormat.Extension(kind.Value), StringComparison.Ordinal),
                "The examples have the file names of the time their schema versions were published.");
            var json = File.ReadAllText(file);
            SchemaValidator.AssertValid(kind.Value, json);
            Assert.AreEqual(kind.Value, DrawingFileSerializer.ReadHeader(json).Kind);
            switch (kind.Value)
            {
                case DrawingFileKind.EndProfile: DrawingFileSerializer.DeserializeEndProfile(json); break;
                case DrawingFileKind.Module: DrawingFileSerializer.DeserializeModule(json); break;
                case DrawingFileKind.Catalogue: DrawingFileSerializer.DeserializeCatalogue(json); break;
                case DrawingFileKind.Locality: DrawingFileSerializer.DeserializeLocalityDrawing(json); break;
                case DrawingFileKind.Layout: DrawingFileSerializer.DeserializeLayoutDrawing(json); break;
                default: Assert.Fail($"{Path.GetFileName(file)}: no reader for {kind}."); break;
            }
        }
    }
}
