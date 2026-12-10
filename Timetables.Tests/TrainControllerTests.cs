using System.Globalization;
using System.Text.Json.Nodes;
using Tellurian.Trains.Models.Timetables.Json;

namespace Tellurian.Trains.Models.Timetables.Tests;

/// <summary>
/// The train controllers of a meeting: the catalogue and how it is kept, the dispatch stretches and lists they divide,
/// the rules for where they sit and what they work, and deleting them. See <see cref="TrainControllerBranch"/>.
/// </summary>
[TestClass]
public class TrainControllerTests
{
    private static readonly SessionsSettings Settings = SessionsSettings.UseSessions(14);

    [TestInitialize]
    public void UseInvariantCulture()
    {
        CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
    }

    private static string[] Stretches(Timetable timetable) =>
        [.. timetable.DispatchStretches.Select(d => d.ToString()).Order(StringComparer.Ordinal)];

    [TestMethod]
    public void TheControllersAndWhatTheyWorkAreKeptInThePlanFile()
    {
        var branch = TrainControllerBranch.Create();
        Assert.IsTrue(branch.Timetable.SetStation(branch.Zulu, branch.Juliet));
        var expected = PlanFingerprint.Of(branch.Plan);

        var json = PlanFile.Write(branch.Plan);
        var restored = PlanFile.Read(json);

        // The train categories are reconciled on reading, so only what the controllers concern is compared.
        var actual = PlanFingerprint.Of(restored);
        Assert.AreEqual(expected["train controllers"], actual["train controllers"]);
        Assert.AreEqual(expected["location planning"], actual["location planning"]);
        Assert.AreEqual(expected["dispatch stretches"], actual["dispatch stretches"]);
        var timetable = JsonNode.Parse(json)!["plan"]!["timetable"]!;
        var controller = timetable["trainControllers"]!.AsArray().Single()!;
        Assert.AreEqual("Zugleiter Nebenbahn", controller["name"]!.GetValue<string>());
        Assert.AreEqual(TrainControllerBranch.ZuluPhone, controller["phoneNumber"]!.GetValue<int>());
        Assert.AreEqual(branch.Juliet.Id, controller["stationId"]!.GetValue<int>());
        Assert.HasCount(3, timetable["locationPlanning"]!.AsArray().Where(p => p!["trainControllerId"]?.GetValue<int>() == branch.Zulu.Id));
        var zulu = restored.Timetable.TrainControllers.Single();
        Assert.AreEqual(branch.Juliet, restored.Timetable.StationOf(zulu));
        Assert.AreSequenceEqual(new OperationLocation[] { branch.Bravo, branch.Charlie, branch.Echo }, restored.Timetable.LocationsWorkedBy(zulu).ToArray());
    }

    [TestMethod]
    public void APlanWrittenWithoutControllersIsReadWithNone()
    {
        var branch = TrainControllerBranch.Create(withController: false);
        var root = JsonNode.Parse(PlanFile.Write(branch.Plan))!;
        root["plan"]!["timetable"]!.AsObject().Remove("trainControllers");

        var restored = PlanFile.Read(root.ToJsonString());

        Assert.IsEmpty(restored.Timetable.TrainControllers);
    }

    [TestMethod]
    public void AControllerGetsAnIdNoOtherHas()
    {
        var branch = TrainControllerBranch.Create();

        var second = branch.Timetable.CreateTrainController("Zugleiter Hafenbahn");

        Assert.AreEqual(branch.Zulu.Id + 1, second.Id);
        Assert.AreSame(second, branch.Timetable.FindTrainController(second.Id));
    }

    [TestMethod]
    public void EveryLocationTheControllerWorksEndsADispatchStretch()
    {
        var branch = TrainControllerBranch.Create(withTrains: false);

        Assert.IsTrue(branch.Timetable.IsDispatchEndpoint(branch.Bravo));
        Assert.IsFalse(branch.Bravo.IsDispatchEndpoint, "The layout alone knows nothing of the meeting's train controllers.");
        Assert.AreSequenceEqual(new[] { "Bravo-Charlie", "Charlie-Echo", "Juliet-Bravo", "Mike-Juliet" }, Stretches(branch.Timetable));
        Assert.AreSequenceEqual(new[] { "Mike-Juliet" }, [.. branch.Plan.Layout.CreateDispatchStretches().Select(d => d.ToString())],
            "Without the controller the branch ends nowhere anybody clears trains.");
    }

    [TestMethod]
    public void AControllerSittingAtTheJunctionDividesTheBranchTheSameWay()
    {
        var branch = TrainControllerBranch.Create(withTrains: false);
        branch.Timetable.SetStation(branch.Zulu, branch.Juliet);

        branch.Timetable.DispatchStretches = branch.Timetable.CreateDispatchStretches();

        Assert.AreSequenceEqual(new[] { "Bravo-Charlie", "Charlie-Echo", "Juliet-Bravo", "Mike-Juliet" }, Stretches(branch.Timetable));
    }

    [TestMethod]
    public void ATrainControllerTakesPrecedenceOverTheLayoutsControllingStation()
    {
        var branch = TrainControllerBranch.Create(withTrains: false);
        branch.Bravo.ControlledBy = branch.Juliet;

        Assert.AreEqual(branch.Zulu, branch.Timetable.DispatcherOf(branch.Bravo) switch
        {
            TrainController controller => controller,
            Station => null,
            null => null,
        });
        Assert.AreSequenceEqual(new OperationLocation[] { branch.Juliet }, branch.Timetable.LocationsDispatchedBy(branch.Juliet).ToArray());
        Assert.AreSequenceEqual(new OperationLocation[] { branch.Juliet, branch.Bravo }, branch.Plan.Layout.LocationsDispatchedBy(branch.Juliet).ToArray(),
            "The layout's own answer is unchanged.");
    }

    [TestMethod]
    public void NobodyDispatchesAnUnmannedStationNobodyWorks()
    {
        var branch = TrainControllerBranch.Create(withTrains: false, withController: false);

        Assert.IsTrue(branch.Timetable.DispatcherOf(branch.Bravo) is null);
        Assert.IsNull(branch.Timetable.DispatchingStationOf(branch.Bravo));
    }

    [TestMethod]
    public void ADeskHasADispatchListOfItsOwnWithEveryReportInTimeOrderAlsoAtTheJunction()
    {
        var branch = TrainControllerBranch.Create();

        var rows = branch.Timetable.Clearances(branch.Zulu, Settings, branch.Plan);

        Assert.IsTrue(branch.Timetable.HasDispatchListOfItsOwn(branch.Zulu));
        Assert.AreSequenceEqual(new[] { branch.Zulu }, branch.Timetable.TrainControllersWithDispatchListOfTheirOwn.ToArray());
        Assert.AreSequenceEqual(
            new[] { "1 J Departure", "1 B Arrival", "1 B Departure", "1 C Arrival", "1 C Departure", "1 E Arrival", "2 E Departure", "2 C Arrival", "2 C Departure", "2 B Arrival", "2 B Departure", "2 J Arrival" },
            rows.Select(r => $"{r.Call.Train.Number} {r.Call.OperationLocation.Signature} {r.Kind}").ToArray());
        Assert.IsTrue(rows.All(r => r.IsRemote));
    }

    [TestMethod]
    public void ADeskRingsTheStationsWhereItsLineEnds()
    {
        var branch = TrainControllerBranch.Create(withTrains: false);

        Assert.AreSequenceEqual(new[] { branch.Juliet }, branch.Timetable.DispatchNeighboursOf(branch.Zulu).ToArray());
        Assert.IsEmpty(branch.Timetable.DispatchNeighboursOf(branch.Juliet).Where(s => s.Equals(branch.Bravo)));
        Assert.AreSequenceEqual(new[] { branch.Mike }, branch.Timetable.DispatchNeighboursOf(branch.Juliet).ToArray(),
            "A desk has no station to ring; Juliet rings the desk from the controller's own number.");
    }

    [TestMethod]
    public void TheJunctionRingsADeskWhereItsBranchBegins()
    {
        var branch = TrainControllerBranch.Create(withTrains: false);

        Assert.AreSequenceEqual(new[] { branch.Zulu }, branch.Timetable.TrainControllerNeighboursOf(branch.Juliet).ToArray());
        Assert.IsEmpty(branch.Timetable.TrainControllerNeighboursOf(branch.Mike), "Mike has no dispatch stretch to the branch.");
    }

    [TestMethod]
    public void AControllerSeatedAtAMannedStationIsRungThroughTheStation()
    {
        var branch = TrainControllerBranch.Create(withTrains: false);
        Assert.IsTrue(branch.Timetable.SetStation(branch.Zulu, branch.Mike));

        Assert.IsEmpty(branch.Timetable.TrainControllerNeighboursOf(branch.Juliet), "Juliet rings Mike, where the controller sits.");

        branch.Mike.IsManned = false;
        Assert.AreSequenceEqual(new[] { branch.Zulu }, branch.Timetable.TrainControllerNeighboursOf(branch.Juliet),
            "A seat at a station no longer manned is a desk of its own.");
    }

    [TestMethod]
    public void TheStationAControllerSitsAtCarriesItsRows()
    {
        var branch = TrainControllerBranch.Create();
        branch.Timetable.SetStation(branch.Zulu, branch.Juliet);

        var rows = branch.Juliet.Clearances(branch.Timetable.Trains, Settings, branch.Plan);

        Assert.IsFalse(branch.Timetable.HasDispatchListOfItsOwn(branch.Zulu), "Its rows are on Juliet's list already.");
        Assert.IsEmpty(branch.Timetable.TrainControllersWithDispatchListOfTheirOwn);
        Assert.AreSequenceEqual(new OperationLocation[] { branch.Juliet, branch.Bravo, branch.Charlie, branch.Echo },
            branch.Timetable.LocationsDispatchedBy(branch.Juliet).ToArray());
        Assert.HasCount(10, rows.Where(r => r.IsRemote), "Every report from the branch is a row, even right beside Juliet.");
        Assert.HasCount(4, rows.Where(r => !r.IsRemote));
        Assert.IsEmpty(branch.Timetable.DispatchNeighboursOf(branch.Zulu), "The controller sits where its line ends.");
        Assert.AreSequenceEqual(new[] { branch.Mike }, branch.Timetable.DispatchNeighboursOf(branch.Juliet).ToArray());
        Assert.AreEqual(branch.Juliet, branch.Timetable.DispatchingStationOf(branch.Echo));
    }

    [TestMethod]
    public void AControllerSittingAtAStationIsRungOnItsNumberWhereItHasNoneOfItsOwn()
    {
        var branch = TrainControllerBranch.Create(withTrains: false);
        branch.Zulu.PhoneNumber = null;

        Assert.IsNull(branch.Timetable.PhoneNumberOf(branch.Zulu), "A desk without a number has none.");
        branch.Timetable.SetStation(branch.Zulu, branch.Juliet);
        Assert.AreEqual(TrainControllerBranch.JulietPhone, branch.Timetable.PhoneNumberOf(branch.Zulu));
        branch.Zulu.PhoneNumber = TrainControllerBranch.ZuluPhone;
        Assert.AreEqual(TrainControllerBranch.ZuluPhone, branch.Timetable.PhoneNumberOf(branch.Zulu), "Its own number comes first.");
    }

    [TestMethod]
    public void AControllerSitsOnlyAtAMannedStation()
    {
        var branch = TrainControllerBranch.Create(withTrains: false);

        Assert.IsFalse(branch.Timetable.SetStation(branch.Zulu, branch.Bravo));
        Assert.IsNull(branch.Zulu.StationId);
        Assert.IsTrue(branch.Timetable.SetStation(branch.Zulu, branch.Juliet));
        Assert.IsTrue(branch.Timetable.SetStation(branch.Zulu, null));
        Assert.IsNull(branch.Zulu.StationId);
    }

    [TestMethod]
    public void AControllerWorksOnlyWhereALocationCanBeWorkedFromAfar()
    {
        var branch = TrainControllerBranch.Create(withTrains: false);
        var blockPost = new SignalControlledLocation(9, "Post", "P");

        Assert.IsFalse(branch.Timetable.SetTrainController(branch.Juliet, branch.Zulu), "A manned station works itself.");
        Assert.IsFalse(branch.Timetable.SetTrainController(blockPost, branch.Zulu), "A block post has no route of its own.");
        Assert.IsTrue(new IndustrialArea(8, "Works", "W").CanBeWorkedByTrainController);
        Assert.IsTrue(new SignalControlledLocation(7, "Loop", "L") { TrainsCanCross = true }.CanBeWorkedByTrainController);
        Assert.IsFalse(new OtherLocation(6, "Halt", "H").CanBeWorkedByTrainController);
        Assert.IsTrue(branch.Timetable.SetTrainController(branch.Bravo, null));
        Assert.IsNull(branch.Timetable.TrainControllerOf(branch.Bravo));
    }

    [TestMethod]
    public void WhatIsNotInForceIsKeptAndReported()
    {
        var branch = TrainControllerBranch.Create(withTrains: false);
        branch.Timetable.SetStation(branch.Zulu, branch.Juliet);
        branch.Bravo.IsManned = true;
        branch.Juliet.IsManned = false;

        var warnings = branch.Plan.GetValidationErrors(new ValidationSettings()).Where(e => e.ErrorType == ValidationErrorType.TrainControllerIgnored).ToList();

        Assert.IsNull(branch.Timetable.TrainControllerOf(branch.Bravo), "A manned station works itself.");
        Assert.AreEqual(branch.Zulu.Id, branch.Timetable.PlanningOf(branch.Bravo).TrainControllerId, "Kept, for when the change is undone.");
        Assert.IsNull(branch.Timetable.StationOf(branch.Zulu));
        Assert.IsTrue(branch.Timetable.HasDispatchListOfItsOwn(branch.Zulu), "A controller whose station is unmanned works from a desk.");
        Assert.AreSequenceEqual(
            new[]
            {
                "Operation location Bravo can't be worked by a train controller, so Zugleiter Nebenbahn is ignored there.",
                "Train controller Zugleiter Nebenbahn sits at Juliet, which is not a manned station, so it works from a desk of its own.",
            },
            warnings.Select(w => w.Message.Text).ToArray());
        Assert.IsTrue(warnings.All(w => w.Scope == ValidationScope.Layout && w.Message.Severity == Severity.Warning));
    }

    [TestMethod]
    public void TrainsCanMeetAtAnUnmannedStationTheControllerWorks()
    {
        var branch = TrainControllerBranch.Create(withTrains: false);
        branch.Run(1, (branch.Juliet, 0, 0), (branch.Bravo, 10, 15), (branch.Charlie, 25, 25));
        branch.Run(2, (branch.Charlie, 0, 0), (branch.Bravo, 10, 15), (branch.Juliet, 25, 25));

        Assert.IsEmpty(StretchConflicts(branch));

        branch.Timetable.SetTrainController(branch.Bravo, null);
        branch.Timetable.DispatchStretches = branch.Timetable.CreateDispatchStretches();
        Assert.HasCount(1, StretchConflicts(branch), "Nobody can let two trains meet where nobody works the location.");

        static List<ValidationError> StretchConflicts(TrainControllerBranch branch) =>
            [.. branch.Plan.GetValidationErrors(new ValidationSettings()).Where(e => e.ErrorType == ValidationErrorType.TrackStretchConflict)];
    }

    [TestMethod]
    public void AControllerWorkingLocationsCannotBeDeleted()
    {
        var branch = TrainControllerBranch.Create(withTrains: false);

        var result = branch.Plan.TryDelete(branch.Zulu);

        Assert.IsInstanceOfType<DeletionResult.Failure>(result);
        var failure = (DeletionResult.Failure)result;
        Assert.AreSequenceEqual(new[] { "Bravo", "Charlie", "Echo" }, failure.References.Select(r => r.Name).ToArray());
        Assert.HasCount(1, branch.Timetable.TrainControllers);
        Assert.AreEqual("Train controller", result.SubjectClassName);
    }

    [TestMethod]
    public void AChoiceNotInForceDoesNotStopTheControllerBeingDeletedAndIsCleared()
    {
        var branch = TrainControllerBranch.Create(withTrains: false);
        branch.Timetable.SetTrainController(branch.Charlie, null);
        branch.Timetable.SetTrainController(branch.Echo, null);
        branch.Bravo.IsManned = true;
        Assert.IsTrue(branch.Plan.GetValidationErrors(new ValidationSettings()).Any(e => e.ErrorType == ValidationErrorType.TrainControllerIgnored),
            "The choice not in force is still reported while the controller exists.");

        Assert.IsTrue(branch.Plan.MayDelete(branch.Zulu).IsSuccess, "A manned station cannot be worked by a train controller, so the form cannot clear it there.");
        Assert.IsTrue(branch.Plan.TryDelete(branch.Zulu).IsSuccess);

        Assert.IsEmpty(branch.Timetable.TrainControllers);
        Assert.IsNull(branch.Timetable.PlanningOf(branch.Bravo).TrainControllerId);
        Assert.IsFalse(branch.Plan.GetValidationErrors(new ValidationSettings()).Any(e => e.ErrorType == ValidationErrorType.TrainControllerIgnored));
    }

    [TestMethod]
    public void AControllerWorkingNothingIsDeleted()
    {
        var branch = TrainControllerBranch.Create(withTrains: false, withController: false);

        Assert.IsTrue(branch.Plan.MayDelete(branch.Zulu).IsSuccess);
        Assert.IsTrue(branch.Plan.TryDelete(branch.Zulu).IsSuccess);
        Assert.IsEmpty(branch.Timetable.TrainControllers);
    }

    [TestMethod]
    public void DeletingALocationTheControllerWorksForgetsIt()
    {
        var branch = TrainControllerBranch.Create(withTrains: false);

        Assert.IsTrue(branch.Plan.TryDelete(branch.Echo).IsSuccess);

        Assert.AreSequenceEqual(new OperationLocation[] { branch.Bravo, branch.Charlie }, branch.Timetable.LocationsWorkedBy(branch.Zulu).ToArray());
        Assert.AreSequenceEqual(new[] { "Bravo-Charlie", "Juliet-Bravo", "Mike-Juliet" }, Stretches(branch.Timetable),
            "The dispatch stretches are generated again with the controller's locations.");
    }

    [TestMethod]
    public void DeletingTheStationAControllerSitsAtLeavesItAtADesk()
    {
        var branch = TrainControllerBranch.Create(withTrains: false);
        branch.Timetable.SetStation(branch.Zulu, branch.Mike);

        var preview = branch.Plan.PreviewDelete(branch.Mike);
        Assert.IsTrue(branch.Plan.TryDelete(branch.Mike).IsSuccess);

        Assert.AreSequenceEqual(new[] { branch.Zulu }, preview.TrainControllersUnseated.ToArray());
        Assert.IsNull(branch.Zulu.StationId);
    }
}
