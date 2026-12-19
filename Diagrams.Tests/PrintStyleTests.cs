using Tellurian.Trains.Models.Layouts;
using Tellurian.Trains.Models.Timetables;

namespace Tellurian.Trains.Models.Diagrams.Tests;

/// <summary>Verifies that the print style draws a plan as the Timetable Planner has always drawn it.</summary>
[TestClass]
public class PrintStyleTests
{
    // A ═ B ─ C in red, where blue runs over A ═ B too, and B ─ D that no timetable stretch runs over.
    private static Timetable CreateTimetable()
    {
        var layout = new Layout { Name = "Test" };
        var timetable = new Timetable("Test", layout);
        var a = layout.Add(new Station(1, "Aby", "A"));
        var b = layout.Add(new Station(2, "Bby", "Bby"));
        var c = layout.Add(new Station(3, "Cby", "C"));
        var d = layout.Add(new Station(4, "Dby", "D"));
        var ab = layout.Add(new TrackStretch(1, a, b, 10, 2));
        var bc = layout.Add(new TrackStretch(2, b, c, 10));
        layout.Add(new TrackStretch(3, b, d, 10));
        var red = new TimetableStretch(1, "1") { Color = "red" };
        red.AddLast(ab);
        red.AddLast(bc);
        timetable.Add(red);
        var blue = new TimetableStretch(2, "2") { Color = "blue" };
        blue.AddLast(ab);
        timetable.Add(blue);
        timetable.SetTopologyPosition(a, 0, 0);
        timetable.SetTopologyPosition(b, 100, 0);
        timetable.SetTopologyPosition(c, 200, 0);
        timetable.SetTopologyPosition(d, 100, 72);
        return timetable;
    }

    private static Diagram Draw(Timetable timetable) =>
        DiagramStyles.Print.Draw(timetable.ToLayoutTopology(), DiagramContent.Empty);

    [TestMethod]
    public void LinesHaveTheirTracksAndTheColoursOfTheirStretches()
    {
        DiagramLine[] expected =
        [
            new(0, -3.25, 100, -3.25, "red", 4) { HasRoundEnds = true },
            new(0, 3.25, 100, 3.25, "red", 4) { HasRoundEnds = true },
            new(0, 0, 100, 0, "blue", 5) { Dashes = "5 11" },
            new(100, 0, 200, 0, "red", 10) { HasRoundEnds = true },
            new(100, 0, 100, 72, "#b9b9c2", 10) { HasRoundEnds = true },
        ];

        Assert.AreSequenceEqual(expected, Draw(CreateTimetable()).Shapes.OfType<DiagramLine>());
    }

    // D has its line from above, so its signature is below it.
    [TestMethod]
    public void PlacesCoverTheLinesAndHaveTheirSignatureClearOfThem()
    {
        var shapes = Draw(CreateTimetable()).Shapes;

        Assert.AreSequenceEqual(shapes.OfType<DiagramLine>(), shapes.Take(5));
        Assert.AreSequenceEqual(new[] { (0.0, 0.0), (100, 0), (200, 0), (100, 72) }, shapes.OfType<DiagramCircle>().Select(c => (c.X, c.Y)));
        Assert.AreSequenceEqual(
            new[] { ("A", 0.0, -10.0), ("Bby", 100, -10), ("C", 200, -10), ("D", 100, 94) },
            shapes.OfType<DiagramText>().Select(t => (t.Text, t.X, t.Y)));
    }

    [TestMethod]
    public void FrameIsThatOfTheTopologyDiagram()
    {
        var timetable = CreateTimetable();
        var expected = TopologyDiagram.Build(timetable);

        var frame = Draw(timetable).Frame;

        Assert.AreEqual(expected.MinX, frame.X, 0.001);
        Assert.AreEqual(expected.MinY, frame.Y, 0.001);
        Assert.AreEqual(expected.Width, frame.Width, 0.001);
        Assert.AreEqual(expected.Height, frame.Height, 0.001);
    }

    [TestMethod]
    public void LayoutWithoutTrackIsDrawnEmpty() =>
        Assert.IsEmpty(Draw(new Timetable("Empty", new Layout { Name = "Empty" })).Shapes);
}
