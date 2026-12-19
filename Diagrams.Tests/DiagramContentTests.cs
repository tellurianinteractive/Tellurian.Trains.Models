using Tellurian.Trains.Models.Timetables;

namespace Tellurian.Trains.Models.Diagrams.Tests;

[TestClass]
public class DiagramContentTests
{
    [TestMethod]
    public void SectionIsFreeUnlessAnotherStateIsGiven()
    {
        var content = new DiagramContent
        {
            States = new Dictionary<TrackSection, SectionState> { [new LineTrackSection(1, 2, 1)] = SectionState.Occupied },
        };

        Assert.AreEqual(SectionState.Occupied, content.StateOf(new LineTrackSection(1, 2, 1)));
        Assert.AreEqual(SectionState.Free, content.StateOf(new LineTrackSection(1, 2, 2)));
    }
}
