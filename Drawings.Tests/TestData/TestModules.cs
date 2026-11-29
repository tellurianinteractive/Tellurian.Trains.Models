namespace Tellurian.Trains.Models.Drawings.Tests;

/// <summary>
/// Modules for file format and view tests, read from module files in <c>Json/TestData</c> (<c>test-*.module.json</c>).
/// Module Draw auto-drew them from <see cref="TestCatalogue"/> (and the template station and the double-track straight
/// from <see cref="SampleCatalogue"/>), as its own tests do; auto-draw is Module Draw's, so the results are kept here as
/// files. Each call reads a new copy.
/// </summary>
internal static class TestModules
{
    /// <summary>A straight module of 1200 mm with a FREMO single-track exit at each end.</summary>
    public static Module Straight() => Read("straight");

    /// <summary>A curve of radius 2000 mm and 30°.</summary>
    public static Module Curve() => Read("curve");

    /// <summary>A double-track terminus with one exit.</summary>
    public static Module Terminus() => Read("terminus");

    /// <summary>A station of three sections, 3000 × 600 mm, without station tracks.</summary>
    public static Module Station() => Read("station");

    /// <summary>A straight module with three exits.</summary>
    public static Module Junction() => Read("junction");

    /// <summary>A double-track module whose exits have different track centres.</summary>
    public static Module Transition() => Read("transition");

    /// <summary>A module with one track element of every kind, owners, labels and an operation location.</summary>
    public static Module WithEverything() => Read("with-everything");

    /// <summary>
    /// A plain-line module named Station, made by Module Draw's straight-and-curve template from
    /// <see cref="SampleCatalogue"/>: 1500 mm straight and a curve of radius 2000 mm and 15°.
    /// </summary>
    public static Module TemplateStation() => Read("template-station");

    /// <summary>A straight module of 1200 mm with FREMO double-track exits, auto-drawn from <see cref="SampleCatalogue"/>.</summary>
    public static Module SampleStraight() => Read("sample-straight");

    /// <summary>The text of a module file in <c>Json/TestData</c>.</summary>
    public static string Json(string name) => File.ReadAllText(Path.Combine("TestData", $"test-{name}.module.json"));

    private static Module Read(string name) => DrawingFileSerializer.DeserializeModule(Json(name)).Module;
}
