namespace Tellurian.Trains.Models.Drawings.Tests;

/// <summary>
/// A locality drawing and a layout drawing with every kind of element, for file format tests, read from files in
/// <c>Json/TestData</c> that Module Draw wrote from its test data. Each call reads a new copy.
/// </summary>
internal static class TestLocalities
{
    public const double Width = 12000;
    public const double Depth = 8000;

    /// <summary>A 12 × 8 m locality with two pillars, furniture, a door, an emergency exit and a no-go zone.</summary>
    public static LocalityDrawing Club() => DrawingFileSerializer.DeserializeLocalityDrawing(Text("test-club.hall.json"));

    /// <summary>
    /// A layout drawing in <see cref="Club"/> with a main line (straight, turned curve, junction) anchored at the
    /// straight, a branch from the junction to a terminus, a joint override, a public area, a walking path and an
    /// acknowledgement. The modules have the ids 1 to 4 in that order. Its end profiles are those of
    /// <see cref="TestCatalogue"/>.
    /// </summary>
    public static LayoutDrawing Plan() => DrawingFileSerializer.DeserializeLayoutDrawing(Text("test-club-meeting.hallplan.json"));

    private static string Text(string name) => File.ReadAllText(Path.Combine("TestData", name));
}
