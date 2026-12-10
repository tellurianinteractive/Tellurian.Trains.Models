using System.Globalization;
using System.Text.Json.Nodes;
using Tellurian.Trains.Models.Timetables.Json;

namespace Tellurian.Trains.Models.Timetables.Tests;

/// <summary>
/// How a station's dispatch list sets out a train that arrives and departs (<see cref="DispatchListLayout"/>): never
/// by whether it stops or by its times. Juliet's list on the <see cref="TrainControllerBranch"/>, without a controller.
/// </summary>
[TestClass]
public class DispatchListLayoutTests
{
    private static readonly SessionsSettings Settings = SessionsSettings.UseSessions(14);

    [TestInitialize]
    public void UseInvariantCulture()
    {
        CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
    }

    [TestMethod]
    public void TwoRowsGivesEveryTrainThatArrivesAndDepartsAnArrivalAndADeparture()
    {
        var branch = CreateWithFourKindsOfCall();

        Assert.AreSequenceEqual(
            new[]
            {
                "1 Arrival 08:10", "1 Departure 08:12",
                "2 Arrival 08:30", "2 Departure 08:30",
                "3 Arrival 08:50", "3 Departure 08:53",
                "4 Arrival 09:10", "4 Departure 09:10",
                "5 Departure 09:20", "6 Arrival 09:40",
            },
            Rows(branch));
    }

    [TestMethod]
    public void CompactGivesOneRowAtTheDepartureTime()
    {
        var branch = CreateWithFourKindsOfCall();
        branch.Timetable.Settings.General.DispatchListLayout = DispatchListLayout.Compact;

        Assert.AreSequenceEqual(
            new[]
            {
                "1 ArrivalAndDeparture 08:12", "2 ArrivalAndDeparture 08:30", "3 ArrivalAndDeparture 08:53", "4 ArrivalAndDeparture 09:10",
                "5 Departure 09:20", "6 Arrival 09:40",
            },
            Rows(branch));
        Assert.IsTrue(branch.Juliet.Clearances(branch.Timetable.Trains, Settings, branch.Plan).All(row => row.IsSole));
    }

    [TestMethod]
    public void ThePlanKeepsItsLayoutAndAnOlderPlanReadsAsTwoRows()
    {
        var branch = TrainControllerBranch.Create(withController: false);
        branch.Timetable.Settings.General.DispatchListLayout = DispatchListLayout.Compact;

        var json = PlanFile.Write(branch.Plan);
        var general = JsonNode.Parse(json)!["plan"]!["timetable"]!["settings"]!["general"]!;
        Assert.AreEqual("Compact", general["dispatchListLayout"]!.GetValue<string>());
        Assert.AreEqual(DispatchListLayout.Compact, PlanFile.Read(json).Timetable.Settings.General.DispatchListLayout);

        var older = JsonNode.Parse(json)!;
        older["plan"]!["timetable"]!["settings"]!["general"]!.AsObject().Remove("dispatchListLayout");
        Assert.AreEqual(DispatchListLayout.TwoRows, PlanFile.Read(older.ToJsonString()).Timetable.Settings.General.DispatchListLayout);
    }

    // Trains through Juliet: 1 stops with a dwell, 2 stops with equal times, 3 waits without stopping, 4 runs straight
    // through; 5 starts at Juliet and 6 ends there.
    private static TrainControllerBranch CreateWithFourKindsOfCall()
    {
        var branch = TrainControllerBranch.Create(withTrains: false, withController: false);
        _ = branch.Run(1, (branch.Mike, 0, 0), (branch.Juliet, 10, 12), (branch.Bravo, 20, 20));
        var two = branch.Run(2, (branch.Mike, 20, 20), (branch.Juliet, 30, 30), (branch.Bravo, 40, 40));
        var stop = TrainControllerBranch.CallAt(two, branch.Juliet);
        stop.IsArrival = stop.IsDeparture = true;
        var three = branch.Run(3, (branch.Mike, 40, 40), (branch.Juliet, 50, 53), (branch.Bravo, 60, 60));
        var wait = TrainControllerBranch.CallAt(three, branch.Juliet);
        wait.IsArrival = wait.IsDeparture = false;
        _ = branch.Run(4, (branch.Mike, 60, 60), (branch.Juliet, 70, 70), (branch.Bravo, 80, 80));
        _ = branch.Run(5, (branch.Juliet, 80, 80), (branch.Bravo, 90, 90));
        _ = branch.Run(6, (branch.Mike, 90, 90), (branch.Juliet, 100, 100));
        return branch;
    }

    private static string[] Rows(TrainControllerBranch branch) =>
        [.. branch.Juliet.Clearances(branch.Timetable.Trains, Settings, branch.Plan).Select(row => $"{row.Call.Train.Number} {row.Kind} {row.Time}")];
}
