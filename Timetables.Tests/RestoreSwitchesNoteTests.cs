using System.Globalization;

namespace Tellurian.Trains.Models.Timetables.Tests;

/// <summary>
/// Covers the notes telling the driver to set the switches back to the main track after arriving on, and
/// after leaving, a lockable siding where nobody is on duty.
/// </summary>
[TestClass]
public class RestoreSwitchesNoteTests
{
    private static readonly TrainCategory Freight = new() { Id = 1, Name = "Freight", Prefix = "G", Content = TrainContent.Cargo };

    [TestInitialize]
    public void UseInvariantCulture()
    {
        CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
    }

    [TestMethod]
    public void ATrainWorkingALockableSidingIsToldOnArrivalAndOnDeparture()
    {
        var train = FreightTrain(
            Stop(1, Manned(1), "08:00", "08:10"),
            Stop(2, Siding(lockable: true), "08:30", "09:00"),
            Stop(3, Manned(3), "09:30", "09:40"));

        var notes = train.Calls[1].RestoreSwitchesNotes.ToList();

        Assert.HasCount(2, notes);
        Assert.IsInstanceOfType<RestoreSwitchesAfterArrivalNote>(notes[0]);
        Assert.IsTrue(notes[0].IsForArrival);
        Assert.AreEqual("After arrival, set the switches back to the main track.", notes[0].ToText);
        Assert.IsInstanceOfType<RestoreSwitchesAfterDepartureNote>(notes[1]);
        Assert.IsTrue(notes[1].IsForDeparture);
        Assert.AreEqual("After departure, set the switches back to the main track.", notes[1].ToText);
    }

    [TestMethod]
    public void TheNotesAreInTheDriversNotesButNotTheStations()
    {
        var train = FreightTrain(
            Stop(1, Manned(1), "08:00", "08:10"),
            Stop(2, Siding(lockable: true), "08:30", "09:00"),
            Stop(3, Manned(3), "09:30", "09:40"));
        var call = train.Calls[1];
        var settings = SessionsSettings.UseSessions(14);

        Assert.HasCount(2, call.DriverNotes(Sessions.All, settings).OfType<GeneratedNote>().Where(IsRestoreSwitches));
        Assert.IsFalse(call.StationNotes(Sessions.All, settings).OfType<GeneratedNote>().Any(IsRestoreSwitches),
            "Nobody is on duty there to read a station list.");
    }

    [TestMethod]
    public void ATrackThatIsNotLockableGivesNoNotes()
    {
        var train = FreightTrain(
            Stop(1, Manned(1), "08:00", "08:10"),
            Stop(2, Siding(lockable: false), "08:30", "09:00"),
            Stop(3, Manned(3), "09:30", "09:40"));

        Assert.IsEmpty(train.Calls[1].RestoreSwitchesNotes);
    }

    [TestMethod]
    public void ALocationWithoutAMainTrackGivesNoNotes()
    {
        var train = FreightTrain(
            Stop(1, Manned(1), "08:00", "08:10"),
            Stop(2, Siding(lockable: true, hasMainTrack: false), "08:30", "09:00"),
            Stop(3, Manned(3), "09:30", "09:40"));

        Assert.IsEmpty(train.Calls[1].RestoreSwitchesNotes, "There is no main track to set the switches back to.");
    }

    [TestMethod]
    public void ALockableMainTrackIsItselfTheMainTrack()
    {
        var station = new Station(2, "Bruket", "Bru") { IsManned = false };
        station.Add(new StationTrack(21, "1") { IsLockable = true });
        var train = FreightTrain(
            Stop(1, Manned(1), "08:00", "08:10"),
            Stop(2, station, "08:30", "09:00"),
            Stop(3, Manned(3), "09:30", "09:40"));

        // The train need not leave the main track for the location to have one.
        Assert.HasCount(2, train.Calls[1].RestoreSwitchesNotes);
    }

    [TestMethod]
    public void AtAMannedStationSomebodyOnDutyWorksTheSwitches()
    {
        var station = new Station(2, "Bruket", "Bru") { IsManned = true };
        station.Add(new StationTrack(21, "1") { IsLockable = true });
        var train = FreightTrain(
            Stop(1, Manned(1), "08:00", "08:10"),
            Stop(2, station, "08:30", "09:00"),
            Stop(3, Manned(3), "09:30", "09:40"));

        Assert.IsEmpty(train.Calls[1].RestoreSwitchesNotes);
    }

    [TestMethod]
    public void AnUnmannedStationGivesTheNotes()
    {
        var station = new Station(2, "Bruket", "Bru") { IsManned = false };
        station.Add(new StationTrack(21, "1", isMain: false, isScheduled: true) { IsLockable = true });
        station.Add(new StationTrack(22, "2"));
        var train = FreightTrain(
            Stop(1, Manned(1), "08:00", "08:10"),
            Stop(2, station, "08:30", "09:00"),
            Stop(3, Manned(3), "09:30", "09:40"));

        Assert.HasCount(2, train.Calls[1].RestoreSwitchesNotes);
    }

    [TestMethod]
    public void ATrainPassingThroughIsNotOnTheSiding()
    {
        var siding = Siding(lockable: true);
        var train = FreightTrain(
            Stop(1, Manned(1), "08:00", "08:10"),
            new StationCall(2, siding["1"], Time.FromString("08:30"), Time.FromString("08:30")),
            Stop(3, Manned(3), "09:30", "09:40"));

        Assert.IsEmpty(train.Calls[1].RestoreSwitchesNotes);
    }

    [TestMethod]
    public void ATrainStartingOnTheSidingIsToldOnlyOnDeparture()
    {
        var train = FreightTrain(
            Stop(1, Siding(lockable: true), "08:00", "08:10"),
            Stop(2, Manned(3), "08:30", "08:40"));

        Assert.IsInstanceOfType<RestoreSwitchesAfterDepartureNote>(train.Calls[0].RestoreSwitchesNotes.Single());
    }

    [TestMethod]
    public void ATrainEndingOnTheSidingIsToldOnlyOnArrival()
    {
        var train = FreightTrain(
            Stop(1, Manned(1), "08:00", "08:10"),
            Stop(2, Siding(lockable: true), "08:30", "08:40"));

        Assert.IsInstanceOfType<RestoreSwitchesAfterArrivalNote>(train.Calls[1].RestoreSwitchesNotes.Single());
    }

    private static bool IsRestoreSwitches(GeneratedNote note) =>
        note is RestoreSwitchesAfterArrivalNote or RestoreSwitchesAfterDepartureNote;

    // A location with a main track and a siding "1", which is where the trains in these tests stop.
    private static IndustrialArea Siding(bool lockable, bool hasMainTrack = true)
    {
        var siding = new IndustrialArea(2, "Bruket", "Bru");
        siding.Add(new StationTrack(21, "1", isMain: false, isScheduled: true) { IsLockable = lockable });
        if (hasMainTrack) siding.Add(new StationTrack(22, "2"));
        return siding;
    }

    private static Station Manned(int id)
    {
        var station = new Station(id, $"Station {id}", $"S{id}") { IsManned = true };
        station.Add(new StationTrack(id * 10 + 1, "1"));
        return station;
    }

    private static Train FreightTrain(params StationCall[] calls)
    {
        var train = new Train(1, Freight, 5001) { Category = Freight };
        foreach (var call in calls) train.Add(call);
        return train;
    }

    private static StationCall Stop(int id, OperationLocation at, string arrival, string departure) =>
        new(id, at["1"], Time.FromString(arrival), Time.FromString(departure)) { IsArrival = true, IsDeparture = true };
}
