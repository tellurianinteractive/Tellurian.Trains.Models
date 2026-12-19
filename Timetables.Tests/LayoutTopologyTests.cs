namespace Tellurian.Trains.Models.Timetables.Tests;

/// <summary>
/// Verifies the topology made from the plan alone: which sections there are, where the places are, and which track of a
/// line a train uses.
/// </summary>
[TestClass]
public class LayoutTopologyTests
{
    private const int A = 1;
    private const int Signal = 2;
    private const int B = 3;

    private Timetable _timetable = default!;
    private Layout _layout = default!;

    // A ═ Signal ═ B: double track with a block signal in the middle.
    [TestInitialize]
    public void CreateTimetable()
    {
        _layout = new Layout { Name = "Test" };
        _timetable = new Timetable("Test", _layout);
        var a = _layout.Add(new Station(A, "Aby", "A"));
        var signal = _layout.Add(new SignalControlledLocation(Signal, "Signal", "S"));
        var b = _layout.Add(new Station(B, "Bby", "B"));
        a.Tracks.Add(new StationTrack(12, "2") { DisplayOrder = 2 });
        a.Tracks.Add(new StationTrack(11, "1") { DisplayOrder = 1 });
        a.Tracks.Add(new StationTrack(13, "3", isMain: false, isScheduled: false) { DisplayOrder = 3, IsStub = true });
        b.Tracks.Add(new StationTrack(31, "1"));
        var stretch = new TimetableStretch(7, "7") { Color = "#8B0000" };
        stretch.AddLast(_layout.Add(new TrackStretch(1, a, signal, 10, 2)));
        stretch.AddLast(_layout.Add(new TrackStretch(2, signal, b, 10, 2)));
        _timetable.Add(stretch);
    }

    [TestMethod]
    public void EveryStationTrackIsASectionInDisplayOrder()
    {
        var place = _timetable.ToLayoutTopology().PlaceOf(A)!;

        Assert.AreSequenceEqual(new[] { "1", "2", "3" }, place.Tracks.Select(t => t.Designation));
        Assert.AreSequenceEqual(new[] { 11, 12, 13 }, place.Tracks.Select(t => t.StationTrackId));
    }

    [TestMethod]
    public void LineIsDividedAtABlockSignalAndByTrack()
    {
        var topology = _timetable.ToLayoutTopology();

        Assert.AreSequenceEqual(
            new[] { new LineTrackSection(A, Signal, 1), new(A, Signal, 2), new(Signal, B, 1), new(Signal, B, 2) },
            topology.Sections.OfType<LineTrackSection>());
        Assert.AreEqual(8, topology.Sections.Distinct().Count());
        Assert.IsNull(topology.LineBetween(A, B));
        Assert.AreSame(topology.LineBetween(A, Signal), topology.LineBetween(Signal, A));
        Assert.AreSequenceEqual(new[] { 7 }, topology.LineBetween(A, Signal)!.TimetableStretchIds);
    }

    [TestMethod]
    public void TrackRecordedInBothDirectionsIsOneLine()
    {
        _layout.TrackStretches.Add(new TrackStretch(3, _layout.OperationLocations.Single(l => l.Id == B), _layout.OperationLocations.Single(l => l.Id == Signal), 10, 2));

        Assert.HasCount(2, _timetable.ToLayoutTopology().Lines);
    }

    [TestMethod]
    public void MovedPlaceIsWhereThePlannerPutIt()
    {
        _timetable.SetTopologyPosition(_layout.OperationLocations.Single(l => l.Id == B), 123, 456);

        var place = _timetable.ToLayoutTopology().PlaceOf(B)!;

        Assert.AreEqual((123.0, 456.0), (place.X, place.Y));
    }

    // Track 1 is on the left, looking from A to the signal.
    [TestMethod]
    [DataRow("SE", 1, 2)]
    [DataRow("DK", 2, 1)]
    [DataRow(null, 2, 1)]
    public void TrainUsesTheTrackOfTheCountrysTrafficSide(string? countryCode, int trackFromA, int trackToA)
    {
        _timetable.Settings.Identity.DefaultCountryId = 0;
        foreach (var location in _layout.OperationLocations) location.CountryCode = countryCode;

        var line = _timetable.ToLayoutTopology().LineBetween(A, Signal)!;

        Assert.AreEqual(trackFromA, line.TrackFrom(A).TrackNumber);
        Assert.AreEqual(trackToA, line.TrackFrom(Signal).TrackNumber);
        Assert.Throws<ArgumentException>(() => line.TrackFrom(B));
    }

    [TestMethod]
    [DataRow("SE", TrafficSide.RightHand)]
    [DataRow("DK", TrafficSide.LeftHand)]
    public void TheOtherCountrysSideIsKeptToTheDefaultCountryWhereTheEndsDiffer(string defaultCountryCode, TrafficSide expected)
    {
        _timetable.Settings.Identity.DefaultCountryId = Country.ByCountryCode(defaultCountryCode)!.Id;
        _layout.OperationLocations.Single(l => l.Id == A).CountryCode = "SE";
        _layout.OperationLocations.Single(l => l.Id == Signal).CountryCode = "DK";

        Assert.AreEqual(expected, _timetable.ToLayoutTopology().LineBetween(A, Signal)!.TrafficSide);
    }

    [TestMethod]
    public void BothDirectionsUseTheOnlyTrackOfASingleLine()
    {
        foreach (var stretch in _layout.TrackStretches) stretch.TracksCount = 1;

        var line = _timetable.ToLayoutTopology().LineBetween(A, Signal)!;

        Assert.AreEqual(line.TrackFrom(A), line.TrackFrom(Signal));
    }

    [TestMethod]
    public void LayoutWithoutTrackHasAnEmptyTopology()
    {
        var topology = new Timetable("Empty", new Layout { Name = "Empty" }).ToLayoutTopology();

        Assert.IsEmpty(topology.Places);
        Assert.IsEmpty(topology.Lines);
    }
}
