using System.Globalization;

namespace Tellurian.Trains.Models.Timetables.Tests;

/// <summary>
/// Which calls a train controller handles (<c>train.TrainControllerClearances</c>), seen both as the loco driver's
/// notes and as the controller's rows: at the junction where its line begins, past locations where nobody clears
/// trains (a halt, a block post), and whether the train stands (a stop, or waiting time) or runs straight through. See
/// <see cref="TrainControllerBranch"/>.
/// </summary>
[TestClass]
public class TrainControllerJunctionTests
{
    private const string Halt = "halt";
    private const string BlockPost = "block post";
    private static readonly SessionsSettings Settings = SessionsSettings.UseSessions(14);

    [TestInitialize]
    public void UseInvariantCulture()
    {
        CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
    }

    [TestMethod]
    [DataRow(Halt)]
    [DataRow(BlockPost)]
    public void BetweenTheJunctionAndTheFirstLocationOfTheControllerTheJunctionKeepsItsNotes(string kind)
    {
        var branch = CreateWithInsertedAfter(kind, after: 1);
        var inserted = branch.Inserted!;
        var down = branch.Run(1, (branch.Mike, 0, 0), (branch.Juliet, 10, 12), (inserted, 15, 15), (branch.Bravo, 20, 22), (branch.Echo, 40, 40));
        var up = branch.Run(2, (branch.Echo, 60, 60), (branch.Bravo, 80, 80), (inserted, 85, 85), (branch.Juliet, 90, 92), (branch.Mike, 100, 100));

        Assert.AreSequenceEqual(new[] { "dep: Ask the train controller (☎ 12) for permission to run to Bravo." }, Notes(down, branch.Juliet));
        Assert.AreSequenceEqual(new[] { "arr: Report arrival to the train controller (☎ 12)." }, Notes(up, branch.Juliet));
        Assert.IsEmpty(Notes(down, inserted));
        Assert.IsEmpty(Notes(up, inserted));
        Assert.AreSequenceEqual(new[] { "dep: Report passing and ask the train controller (☎ 12) for permission to run to Juliet." }, Notes(up, branch.Bravo));
        Assert.AreSequenceEqual(
            new[] { "1 J Departure", "1 B Arrival", "1 B Departure", "1 E Arrival", "2 E Departure", "2 B Arrival", "2 B Departure", "2 J Arrival" },
            Rows(branch.Timetable.Clearances(branch.Zulu, Settings, branch.Plan)));
    }

    [TestMethod]
    [DataRow(Halt)]
    [DataRow(BlockPost)]
    public void BetweenTwoLocationsOfTheControllerNothingIsReportedOnTheWay(string kind)
    {
        var branch = CreateWithInsertedAfter(kind, after: 2);
        var inserted = branch.Inserted!;
        var down = branch.Run(1, (branch.Juliet, 10, 12), (branch.Bravo, 20, 22), (inserted, 25, 25), (branch.Charlie, 30, 32), (branch.Echo, 40, 40));
        var up = branch.Run(2, (branch.Echo, 60, 60), (branch.Charlie, 70, 72), (inserted, 75, 75), (branch.Bravo, 80, 82), (branch.Juliet, 90, 90));

        Assert.AreSequenceEqual(
            new[] { "arr: Report arrival to the train controller (☎ 12).", "dep: Ask the train controller (☎ 12) for permission to run to Charlie." },
            Notes(down, branch.Bravo));
        Assert.AreSequenceEqual(
            new[] { "arr: Report arrival to the train controller (☎ 12).", "dep: Ask the train controller (☎ 12) for permission to run to Bravo." },
            Notes(up, branch.Charlie));
        Assert.IsEmpty(Notes(down, inserted));
        Assert.IsEmpty(Notes(up, inserted));
        Assert.IsFalse(branch.Timetable.Clearances(branch.Zulu, Settings, branch.Plan).Any(row => row.Call.OperationLocation.Equals(inserted)));
    }

    [TestMethod]
    [DataRow(Halt)]
    [DataRow(BlockPost)]
    public void AControllerSittingElsewhereHasTheJunctionRowsOnItsStationsList(string kind)
    {
        var branch = CreateWithInsertedAfter(kind, after: 1);
        var inserted = branch.Inserted!;
        Assert.IsTrue(branch.Timetable.SetStation(branch.Zulu, branch.Mike));
        var down = branch.Run(1, (branch.Juliet, 10, 12), (inserted, 15, 15), (branch.Bravo, 20, 20));
        var up = branch.Run(2, (branch.Bravo, 80, 80), (inserted, 85, 85), (branch.Juliet, 90, 92), (branch.Mike, 100, 100));

        var mike = branch.Mike.Clearances(branch.Timetable.Trains, Settings, branch.Plan);
        var juliet = branch.Juliet.Clearances(branch.Timetable.Trains, Settings, branch.Plan);

        Assert.AreSequenceEqual(new[] { "dep: Ask the train controller (☎ 12) for permission to run to Bravo." }, Notes(down, branch.Juliet));
        Assert.AreSequenceEqual(new[] { "arr: Report arrival to the train controller (☎ 12)." }, Notes(up, branch.Juliet));
        Assert.AreSequenceEqual(new[] { "1 J Departure", "1 B Arrival", "2 B Departure", "2 J Arrival", "2 M Arrival" }, Rows(mike));
        Assert.IsTrue(mike.Where(row => !row.Call.OperationLocation.Equals(branch.Mike)).All(row => row.IsRemote));
        Assert.AreSequenceEqual(new[] { "1 J Departure", "2 J Arrival", "2 J Departure" }, Rows(juliet), "The junction's own dispatcher still clears the train there.");
    }

    [TestMethod]
    [DataRow(DispatchListLayout.TwoRows)]
    [DataRow(DispatchListLayout.Compact)]
    public void ADeskAndItsNotesAgreeEveryNotedCallHasItsRows(DispatchListLayout layout)
    {
        var branch = TrainControllerBranch.Create();
        branch.Timetable.Settings.General.DispatchListLayout = layout;

        var noted = branch.Timetable.Trains
            .SelectMany(train => train.Calls)
            .Where(call => call.TrainControllerNotes.Any())
            .Select(call => $"{call.Train.Number} {call.OperationLocation.Signature}")
            .Order(StringComparer.Ordinal);
        var listed = branch.Timetable.Clearances(branch.Zulu, Settings, branch.Plan)
            .Select(row => $"{row.Call.Train.Number} {row.Call.OperationLocation.Signature}")
            .Distinct()
            .Order(StringComparer.Ordinal);

        Assert.AreSequenceEqual(noted.ToArray(), listed.ToArray());
    }

    [TestMethod]
    public void TheTrainStandsWhereItStopsOrWaitsAndOnlyRunningStraightThroughIsReportedInOneCall()
    {
        var branch = TrainControllerBranch.Create(withTrains: false);
        // Down: a non-stop with waiting time at Bravo, a stop with equal times at Charlie.
        var down = branch.Run(1, (branch.Juliet, 0, 0), (branch.Bravo, 10, 12), (branch.Charlie, 20, 20), (branch.Echo, 30, 30));
        var bravo = TrainControllerBranch.CallAt(down, branch.Bravo);
        bravo.IsArrival = bravo.IsDeparture = false;
        var charlie = TrainControllerBranch.CallAt(down, branch.Charlie);
        charlie.IsArrival = charlie.IsDeparture = true;
        // Up: a stop with a dwell at Charlie, a non-stop with equal times at Bravo.
        var up = branch.Run(2, (branch.Echo, 60, 60), (branch.Charlie, 70, 73), (branch.Bravo, 80, 80), (branch.Juliet, 90, 90));

        string[] Stands(string to) => ["arr: Report arrival to the train controller (☎ 12).", $"dep: Ask the train controller (☎ 12) for permission to run to {to}."];
        Assert.AreSequenceEqual(Stands("Charlie"), Notes(down, branch.Bravo), "Waiting without a stop: the train stands.");
        Assert.AreSequenceEqual(Stands("Echo"), Notes(down, branch.Charlie), "A stop, though the times are equal.");
        Assert.AreSequenceEqual(Stands("Bravo"), Notes(up, branch.Charlie), "A stop with a dwell.");
        Assert.AreSequenceEqual(new[] { "dep: Report passing and ask the train controller (☎ 12) for permission to run to Juliet." }, Notes(up, branch.Bravo));
    }

    [TestMethod]
    public void TheControllersRowsFollowTheDispatchListLayoutWhetherTheTrainStandsOrNot()
    {
        var branch = TrainControllerBranch.Create(withTrains: false);
        var down = branch.Run(1, (branch.Juliet, 0, 0), (branch.Bravo, 10, 12), (branch.Charlie, 20, 20), (branch.Echo, 30, 30));
        var bravo = TrainControllerBranch.CallAt(down, branch.Bravo);
        bravo.IsArrival = bravo.IsDeparture = false;

        Assert.AreSequenceEqual(
            new[] { "1 J Departure", "1 B Arrival", "1 B Departure", "1 C Arrival", "1 C Departure", "1 E Arrival" },
            Rows(branch.Timetable.Clearances(branch.Zulu, Settings, branch.Plan)));

        branch.Timetable.Settings.General.DispatchListLayout = DispatchListLayout.Compact;
        var compact = branch.Timetable.Clearances(branch.Zulu, Settings, branch.Plan);

        Assert.AreSequenceEqual(
            new[] { "1 J Departure", "1 B ArrivalAndDeparture", "1 C ArrivalAndDeparture", "1 E Arrival" },
            Rows(compact));
        Assert.AreEqual(bravo.Departure, compact[1].Time, "The one row is given at the departure.");
        Assert.IsTrue(compact[1].IsSole);
    }

    [TestMethod]
    public void AtTheJunctionTheControllerHasOnlyTheSideOfTheCallItHandles()
    {
        var branch = TrainControllerBranch.Create(withTrains: false);
        branch.Timetable.Settings.General.DispatchListLayout = DispatchListLayout.Compact;
        _ = branch.Run(1, (branch.Mike, 0, 0), (branch.Juliet, 10, 10), (branch.Bravo, 20, 20));
        _ = branch.Run(2, (branch.Bravo, 40, 40), (branch.Juliet, 50, 50), (branch.Mike, 60, 60));

        var rows = branch.Timetable.Clearances(branch.Zulu, Settings, branch.Plan);
        Assert.AreSequenceEqual(
            new[] { "1 J Departure", "1 B Arrival", "2 B Departure", "2 J Arrival" },
            Rows(rows),
            "Running through the junction the train goes onto or comes off the line: one side is the controller's.");
        Assert.IsTrue(rows.All(row => row.IsSole), "The one side the controller handles is all it has of the train there.");
    }

    [TestMethod]
    public void AJunctionWorkedFromTheStationTheControllerSitsAtIsLeftToThatStation()
    {
        var branch = CreateWithRemoteJunction(controlledBy: b => b.Juliet);
        var hotel = branch.Inserted!;
        Assert.IsTrue(branch.Timetable.SetStation(branch.Zulu, branch.Juliet));
        var down = branch.Run(1, (hotel, 0, 0), (branch.Bravo, 10, 10));
        var up = branch.Run(2, (branch.Bravo, 40, 40), (hotel, 50, 50));

        Assert.IsEmpty(Notes(down, hotel));
        Assert.IsEmpty(Notes(up, hotel));
        Assert.AreSequenceEqual(
            new[] { "1 H Departure", "1 B Arrival", "2 B Departure", "2 H Arrival" },
            Rows(branch.Juliet.Clearances(branch.Timetable.Trains, Settings, branch.Plan)),
            "Juliet clears the trains at Hotel once, as the station working it, not again as the controller's seat.");
    }

    [TestMethod]
    public void AJunctionWorkedFromAnotherStationGetsTheControllersNotesAndRows()
    {
        var branch = CreateWithRemoteJunction(controlledBy: b => b.Mike);
        var hotel = branch.Inserted!;
        Assert.IsTrue(branch.Timetable.SetStation(branch.Zulu, branch.Juliet));
        var down = branch.Run(1, (hotel, 0, 0), (branch.Bravo, 10, 10));
        var up = branch.Run(2, (branch.Bravo, 40, 40), (hotel, 50, 50));

        Assert.AreSequenceEqual(new[] { "dep: Ask the train controller (☎ 12) for permission to run to Bravo." }, Notes(down, hotel));
        Assert.AreSequenceEqual(new[] { "arr: Report arrival to the train controller (☎ 12)." }, Notes(up, hotel));
        Assert.AreSequenceEqual(
            new[] { "1 H Departure", "1 B Arrival", "2 B Departure", "2 H Arrival" },
            Rows(branch.Juliet.Clearances(branch.Timetable.Trains, Settings, branch.Plan)));
        Assert.AreSequenceEqual(
            new[] { "1 H Departure", "2 H Arrival" },
            Rows(branch.Mike.Clearances(branch.Timetable.Trains, Settings, branch.Plan).Where(row => row.IsRemote)),
            "Mike, working Hotel, clears the trains there too.");
    }

    [TestMethod]
    public void AShuntingTaskInvolvesNoController()
    {
        var branch = TrainControllerBranch.Create(withTrains: false);
        Assert.IsTrue(branch.Timetable.SetStation(branch.Zulu, branch.Juliet));
        var atBravo = AddShuntingTask(branch, 7, TrainControllerBranch.CallAt(branch.Run(1, (branch.Juliet, 0, 0), (branch.Bravo, 10, 10)), branch.Bravo).Track);
        var atJuliet = AddShuntingTask(branch, 8, branch.Juliet.Tracks.First());

        Assert.IsEmpty(atBravo.TrainControllerClearances);
        Assert.IsEmpty(atBravo.ShuntingCall!.TrainControllerNotes);
        Assert.IsFalse(branch.Timetable.Clearances(branch.Zulu, Settings, branch.Plan).Any(row => row.Call.Train == atBravo));
        var juliet = branch.Juliet.Clearances(branch.Timetable.Trains, Settings, branch.Plan);
        Assert.IsFalse(juliet.Any(row => row.Call.Train == atBravo), "Nor on the list of the station the controller sits at.");
        Assert.AreEqual(ClearanceKind.ShuntingTask, juliet.Single(row => row.Call.Train == atJuliet).Kind, "A manned station's own task is unchanged.");
    }

    private static Train AddShuntingTask(TrainControllerBranch branch, int number, StationTrack track)
    {
        var category = new TrainCategory { Id = 2, Name = "Shunting", Prefix = "V", IsShunting = true };
        var task = new Train(number, category, number) { Category = category, Sessions = Sessions.All };
        var start = Time.FromHourAndMinute(9, 0);
        _ = task.Add(new StationCall(number * 10, track, start, start.AddMinutes(30)) { IsArrival = true, IsDeparture = true });
        branch.Timetable.Add(task);
        Assert.IsTrue(task.IsShuntingTask);
        return task;
    }

    // Hotel, an unmanned crossing station between Juliet and Bravo, worked from afar by the station given.
    private static TrainControllerBranch CreateWithRemoteJunction(Func<TrainControllerBranch, Station> controlledBy)
    {
        var branch = TrainControllerBranch.Create(withTrains: false, inserted: (new Station(6, "Hotel", "H"), 1));
        var hotel = branch.Inserted!;
        hotel.ControlledBy = controlledBy(branch);
        branch.Timetable.DispatchStretches = branch.Timetable.CreateDispatchStretches();
        Assert.IsTrue(hotel.IsRemotelyDispatched);
        return branch;
    }

    private static TrainControllerBranch CreateWithInsertedAfter(string kind, int after)
    {
        OperationLocation inserted = kind == Halt
            ? new OtherLocation(6, "Hotel", "H")
            : new SignalControlledLocation(6, "Hotel", "H") { TrainsCanCross = false };
        var branch = TrainControllerBranch.Create(withTrains: false, inserted: (inserted, after));
        Assert.IsFalse(branch.Timetable.IsDispatchEndpoint(inserted));
        if (kind == BlockPost) Assert.IsTrue(inserted.IsBlockPost);
        return branch;
    }

    private static string[] Notes(Train train, OperationLocation location) =>
        [.. TrainControllerBranch.CallAt(train, location).TrainControllerNotes.Select(note => $"{(note.IsForArrival ? "arr" : "dep")}: {note.ToText}")];

    private static string[] Rows(IEnumerable<Clearance> rows) =>
        [.. rows.Select(row => $"{row.Call.Train.Number} {row.Call.OperationLocation.Signature} {row.Kind}")];
}
