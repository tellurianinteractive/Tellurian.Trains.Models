using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Tellurian.Trains.Models.Drawings.Json.Tests;

/// <summary>
/// What Module Draw stores with <see cref="CamelCaseEnumConverter{TEnum}"/>: the camelCase of each kind's value, exactly as
/// before the kinds were renamed (<c>"hall"</c>, <c>"hallPlan"</c>), read back in any case.
/// </summary>
[TestClass]
public sealed class CamelCaseEnumConverterTests
{
    private static readonly JsonSerializerOptions Options = new()
    {
        Converters = { new CamelCaseEnumConverter<DrawingFileKind>() },
        TypeInfoResolver = new DefaultJsonTypeInfoResolver(),
    };

    [TestMethod]
    [DataRow(DrawingFileKind.EndProfile, "endProfile")]
    [DataRow(DrawingFileKind.Module, "module")]
    [DataRow(DrawingFileKind.Locality, "hall")]
    [DataRow(DrawingFileKind.Layout, "hallPlan")]
    [DataRow(DrawingFileKind.Catalogue, "catalogue")]
    public void WritesWhatWasWrittenBeforeTheRename(DrawingFileKind kind, string expected)
    {
        Assert.AreEqual($"\"{expected}\"", JsonSerializer.Serialize(kind, Options));
    }

    [TestMethod]
    [DataRow("hall", DrawingFileKind.Locality)]
    [DataRow("Hall", DrawingFileKind.Locality)]
    [DataRow("HALL", DrawingFileKind.Locality)]
    [DataRow("locality", DrawingFileKind.Locality)]
    [DataRow("Locality", DrawingFileKind.Locality)]
    [DataRow("hallPlan", DrawingFileKind.Layout)]
    [DataRow("HallPlan", DrawingFileKind.Layout)]
    [DataRow("hallplan", DrawingFileKind.Layout)]
    [DataRow("layout", DrawingFileKind.Layout)]
    [DataRow("Layout", DrawingFileKind.Layout)]
    [DataRow("endProfile", DrawingFileKind.EndProfile)]
    [DataRow("EndProfile", DrawingFileKind.EndProfile)]
    [DataRow("ENDPROFILE", DrawingFileKind.EndProfile)]
    [DataRow("module", DrawingFileKind.Module)]
    [DataRow("Catalogue", DrawingFileKind.Catalogue)]
    public void ReadsTheStoredValuesInAnyCase(string stored, DrawingFileKind expected)
    {
        Assert.AreEqual(expected, JsonSerializer.Deserialize<DrawingFileKind>($"\"{stored}\"", Options));
    }

    [TestMethod]
    public void EveryKindReadsBackWhatItWrites()
    {
        foreach (var kind in Enum.GetValues<DrawingFileKind>())
        {
            Assert.AreEqual(kind, JsonSerializer.Deserialize<DrawingFileKind>(JsonSerializer.Serialize(kind, Options), Options));
        }
    }

    [TestMethod]
    public void AKindAsADictionaryKeyIsWrittenAndReadTheSameWay()
    {
        var json = JsonSerializer.Serialize(new Dictionary<DrawingFileKind, int> { [DrawingFileKind.Layout] = 1 }, Options);

        Assert.AreEqual("""{"hallPlan":1}""", json);
        Assert.AreEqual(1, JsonSerializer.Deserialize<Dictionary<DrawingFileKind, int>>("""{"HALLPLAN":1}""", Options)![DrawingFileKind.Layout]);
    }

    [TestMethod]
    [DataRow(DrawingFileKind.Locality, DrawingFileKind.Layout, """{"kind":"hall","optionalKind":"hallPlan"}""")]
    [DataRow(DrawingFileKind.Module, null, """{"kind":"module","optionalKind":null}""")]
    [DataRow(DrawingFileKind.Layout, DrawingFileKind.EndProfile, """{"kind":"hallPlan","optionalKind":"endProfile"}""")]
    public void WritesThroughASourceGeneratedContext(DrawingFileKind kind, DrawingFileKind? optionalKind, string expected)
    {
        var json = JsonSerializer.Serialize(new DrawingFileKinds(kind, optionalKind), CamelCaseEnumConverterJsonContext.Default.DrawingFileKinds);

        Assert.AreEqual(expected, json);
    }

    [TestMethod]
    [DataRow("""{"kind":"hall","optionalKind":"HALLPLAN"}""", DrawingFileKind.Locality, DrawingFileKind.Layout)]
    [DataRow("""{"kind":"Locality","optionalKind":"layout"}""", DrawingFileKind.Locality, DrawingFileKind.Layout)]
    [DataRow("""{"kind":"module","optionalKind":null}""", DrawingFileKind.Module, null)]
    [DataRow("""{"kind":"catalogue"}""", DrawingFileKind.Catalogue, null)]
    public void ReadsThroughASourceGeneratedContext(string json, DrawingFileKind expectedKind, DrawingFileKind? expectedOptionalKind)
    {
        var kinds = JsonSerializer.Deserialize(json, CamelCaseEnumConverterJsonContext.Default.DrawingFileKinds);

        Assert.AreEqual(new DrawingFileKinds(expectedKind, expectedOptionalKind), kinds);
    }

    [TestMethod]
    public void ANumberIsStillRead()
    {
        Assert.AreEqual(DrawingFileKind.Locality, JsonSerializer.Deserialize<DrawingFileKind>("2", Options));
    }

    [TestMethod]
    public void AnUnknownValueIsNotRead()
    {
        Assert.ThrowsExactly<JsonException>(() => JsonSerializer.Deserialize<DrawingFileKind>("\"room\"", Options));
    }
}
