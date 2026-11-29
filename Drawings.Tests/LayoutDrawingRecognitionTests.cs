using System.Text;

namespace Tellurian.Trains.Models.Drawings.Tests;

/// <summary>Telling a layout drawing, or a layout block on its own, from other JSON files by their top level alone.</summary>
[TestClass]
public class LayoutDrawingRecognitionTests
{
    private static bool IsLayoutDrawing(string json) => LayoutDrawingFile.IsLayoutDrawing(Encoding.UTF8.GetBytes(json));

    [TestMethod]
    public void ALayoutDrawingFileIsRecognised()
    {
        Assert.IsTrue(IsLayoutDrawing("""{ "format": "tellurian-drawing", "kind": "HallPlan", "content": { "layout": { "operationLocations": [] } } }"""));
        Assert.IsTrue(IsLayoutDrawing("""{ "content": { }, "kind": "hallplan", "format": "tellurian-drawing" }"""), "in any order, the kind in any case");
    }

    [TestMethod]
    public void ALayoutBlockOnItsOwnIsRecognised()
    {
        Assert.IsTrue(IsLayoutDrawing("""{ "name": "Club meeting", "operationLocations": [ { "kind": "Station", "id": 1 } ] }"""));
        Assert.IsTrue(IsLayoutDrawing("""{ "modules": [] }"""));
    }

    [TestMethod]
    public void OtherFilesAreNot()
    {
        Assert.IsFalse(IsLayoutDrawing("""{ "format": "tellurian-plan", "schemaVersion": 3, "plan": { } }"""), "a plan file");
        Assert.IsFalse(IsLayoutDrawing("""{ "format": "tellurian-drawing", "kind": "Module", "content": { } }"""), "a module of Module Draw");
        Assert.IsFalse(IsLayoutDrawing("""{ "name": "Plan", "timetable": { "layout": { "operationLocations": [] } } }"""), "a plan without envelope");
        Assert.IsFalse(IsLayoutDrawing("""{ "operationLocations": 3 }"""), "not a list");
        Assert.IsFalse(IsLayoutDrawing("""[ 1, 2 ]"""));
        Assert.IsFalse(IsLayoutDrawing("""{ "format": "tellurian-drawing", """), "cut short");
        Assert.IsFalse(IsLayoutDrawing("not json"));
        Assert.IsFalse(IsLayoutDrawing(""));
    }
}
