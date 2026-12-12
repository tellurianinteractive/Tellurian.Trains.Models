using System.Globalization;
using Tellurian.Trains.Models.Timetables.Json;

namespace Tellurian.Trains.Models.Timetables.Tests;

/// <summary>
/// The least time vehicles need between two trains (rule S10): how it is worked out from the categories and the
/// station's loco runaround time, when a shorter turnaround is reported, and that the automatic schedule
/// building keeps to it.
/// </summary>
[TestClass]
public class RequiredTurnaroundTests
{
    // 5 real minutes, the default, at clock speed 5.
    private const int RunaroundMinutes = 25;

    [TestInitialize]
    public void UseInvariantCulture()
    {
        CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
    }

    // Train 1 arrives at Snu at 12:55, and train 2 leaves the way it came after the given minutes.
    private static Plan CreatePlan(int turnaroundMinutes, int arrivingMinimum = 0, int departingMinimum = 0)
    {
        TestDataFactory.Init();
        var arriving = new TrainCategory { Id = 1, Name = "Passenger", Prefix = "P", MinimumTurnaroundMinutes = arrivingMinimum };
        var departing = new TrainCategory { Id = 2, Name = "Express", Prefix = "X", MinimumTurnaroundMinutes = departingMinimum };
        var timetable = TestDataFactory.NewTimetable("Test", TestDataFactory.Layout());
        timetable.Settings.TimeAndSpeed.FastClockSpeed = 5;
        timetable.TrainCategories.Add(arriving);
        timetable.TrainCategories.Add(departing);
        timetable.Add(TestDataFactory.CreateTrainInForwardDirection(arriving, 1, Time.FromHourAndMinute(12, 00)));
        timetable.Add(TestDataFactory.CreateTrainInOppositeDirection(departing, 2, Time.FromHourAndMinute(12, 55).AddMinutes(turnaroundMinutes)));
        foreach (var train in timetable.Trains) train.Sessions = Sessions.All;
        return Plan.Create("Test", timetable);
    }

    private static Train Arriving(Plan plan) => plan.Timetable.Trains.Single(t => t.Number == 1);
    private static Train Departing(Plan plan) => plan.Timetable.Trains.Single(t => t.Number == 2);

    private static Schedule Turn(Plan plan)
    {
        var schedule = plan.CreateSchedule();
        schedule.Append(Arriving(plan).AsTrainPart);
        schedule.Append(Departing(plan).AsTrainPart);
        return schedule;
    }

    private static Schedule TurnWith(Plan plan, params ScheduledObjectType[] vehicles)
    {
        var schedule = Turn(plan);
        var number = 40;
        foreach (var type in vehicles) plan.AssignVehicle(schedule, plan.CreateVehicle(type, "T44", number++, null), Sessions.All);
        return schedule;
    }

    private static Schedule TurnWithLocoAndWagons(Plan plan) => TurnWith(plan, ScheduledObjectType.Locomotive, ScheduledObjectType.Wagonset);

    private static List<ValidationError> TooShort(Plan plan, ValidationSettings? settings = null) =>
        [.. plan.GetValidationErrors(settings ?? new ValidationSettings()).Where(e => e.ErrorType == ValidationErrorType.TurnaroundTooShort)];

    [TestMethod]
    public void ALocomotiveNeedsTimeToRunRoundItsTrain()
    {
        var plan = CreatePlan(RunaroundMinutes - 1);
        var schedule = TurnWithLocoAndWagons(plan);

        var error = TooShort(plan).Single();

        Assert.AreEqual(Severity.Warning, error.Message.Severity);
        Assert.AreSequenceEqual([1, 2], error.Trains.Select(t => t.Number));
        Assert.AreSame(schedule, error.Schedules.Single());
        Assert.AreEqual(Time.FromHourAndMinute(12, 55), error.FromTime);
        Assert.Contains("24 fast-clock min", error.Message.Text);
        Assert.Contains("at least 25 for the loco runaround", error.Message.Text);
        Assert.IsTrue(error.IsShownOnTrains, "Moving a train is how it is mostly put right.");
    }

    [TestMethod]
    public void ExactlyTheRequiredTimeIsEnough()
    {
        var plan = CreatePlan(RunaroundMinutes);
        TurnWithLocoAndWagons(plan);

        Assert.IsEmpty(TooShort(plan));
    }

    [TestMethod]
    public void TheStationsOwnRunaroundTimeWins()
    {
        var plan = CreatePlan(RunaroundMinutes);
        TurnWithLocoAndWagons(plan);
        plan.Timetable.EnsurePlanningOf(Arriving(plan).CallsInRunOrder[^1].OperationLocation).Timings.LocoRunaroundRealMinutes = 6;

        Assert.Contains("at least 30", TooShort(plan).Single().Message.Text);
    }

    [TestMethod]
    [DataRow(ScheduledObjectType.Trainset)]
    [DataRow(ScheduledObjectType.Wagonset)]
    [DataRow(ScheduledObjectType.Locomotive)] // On its own, so there is no train to run round.
    public void VehiclesThatAreNotRunRoundNeedOnlyTheCategorysMinimum(ScheduledObjectType vehicle)
    {
        var plan = CreatePlan(9);
        TurnWith(plan, vehicle);
        Assert.IsEmpty(TooShort(plan));

        Arriving(plan).Category!.MinimumTurnaroundMinutes = 10;
        Assert.Contains("at least 10 for the minimum turnaround of category Passenger", TooShort(plan).Single().Message.Text);
    }

    [TestMethod]
    [DataRow(10, 15, 15, "Express")]
    [DataRow(15, 10, 15, "Passenger")]
    [DataRow(40, 0, 40, "Passenger")]
    [DataRow(10, 15, RunaroundMinutes, null)]
    public void TheLongestTimeAppliesAndTheyAreNotAdded(int arrivingMinimum, int departingMinimum, int expected, string? category)
    {
        var plan = CreatePlan(5, arrivingMinimum, departingMinimum);
        var schedule = expected >= RunaroundMinutes
            ? TurnWithLocoAndWagons(plan)
            : TurnWith(plan, ScheduledObjectType.Trainset);

        var required = plan.TurnaroundBetween(schedule.OrderedParts[0], schedule.OrderedParts[1]);

        Assert.AreEqual(expected, required.Minutes);
        Assert.AreEqual(category, required.Category?.Name);
        Assert.AreEqual(category is null, required.IsForLocoRunaround);
    }

    [TestMethod]
    public void ThePlannersChoiceOfRunaroundIsFollowed()
    {
        var plan = CreatePlan(5);
        var schedule = TurnWithLocoAndWagons(plan);

        schedule.OrderedParts[0].TractionOptions = new TractionOptions { Runaround = RunaroundMode.Never };
        Assert.IsEmpty(TooShort(plan));

        schedule.OrderedParts[0].TractionOptions = new TractionOptions { Runaround = RunaroundMode.Always };
        Assert.ContainsSingle(TooShort(plan));
    }

    [TestMethod]
    public void ALocomotiveThatIsStabledIsNotRunRound()
    {
        var plan = CreatePlan(5);
        var schedule = TurnWithLocoAndWagons(plan);
        schedule.OrderedParts[0].TractionOptions = new TractionOptions { ToLayover = TractionLayover.Stabling };
        schedule.OrderedParts[1].TractionOptions = new TractionOptions { FromLayover = TractionLayover.Stabling };

        Assert.IsEmpty(TooShort(plan));
    }

    [TestMethod]
    public void ATrainContinuingAsTheNextNeedsNoTurnaround()
    {
        var plan = CreatePlan(5, arrivingMinimum: 10);
        TurnWithLocoAndWagons(plan);
        Arriving(plan).ShowContinuesAs = true;

        Assert.IsEmpty(TooShort(plan));
    }

    [TestMethod]
    public void AShuntingTaskNeedsNoTurnaround()
    {
        var plan = CreatePlan(5, arrivingMinimum: 10);
        var schedule = TurnWith(plan, ScheduledObjectType.Trainset);
        Departing(plan).Category!.IsShunting = true;

        Assert.AreEqual(RequiredTurnaround.None, plan.TurnaroundBetween(schedule.OrderedParts[0], schedule.OrderedParts[1]));
    }

    [TestMethod]
    public void ATrainDepartingBeforeTheOtherArrivesIsLeftToTheOverlapRules()
    {
        var plan = CreatePlan(-5);
        var schedule = plan.CreateSchedule();
        schedule.Add(Arriving(plan).AsTrainPart);
        schedule.Add(Departing(plan).AsTrainPart);

        Assert.IsEmpty(TooShort(plan));
    }

    [TestMethod]
    public void AVehicleIsFollowedOverSeveralSchedules()
    {
        var plan = CreatePlan(5, arrivingMinimum: 10);
        var vehicle = plan.CreateVehicle(ScheduledObjectType.Trainset, "Y1", 1, null);
        foreach (var train in new[] { Arriving(plan), Departing(plan) })
        {
            var schedule = plan.CreateSchedule();
            schedule.Append(train.AsTrainPart);
            plan.AssignVehicle(schedule, vehicle, Sessions.All);
        }

        Assert.HasCount(2, TooShort(plan).Single().Schedules);
    }

    [TestMethod]
    public void TrainsOnDifferentSessionsAreNotTurnedRoundBetween()
    {
        var plan = CreatePlan(5, arrivingMinimum: 10);
        TurnWith(plan, ScheduledObjectType.Trainset);
        Arriving(plan).Sessions = SessionsExtensions.FromPeriodNumbers([1], false);
        Departing(plan).Sessions = SessionsExtensions.FromPeriodNumbers([2], false);

        Assert.IsEmpty(TooShort(plan));
    }

    [TestMethod]
    public void BeforeAVehicleIsAssignedOnlyTwoReversibleTrainsNeedNoRunaround()
    {
        var plan = CreatePlan(5);
        Turn(plan);
        Assert.ContainsSingle(TooShort(plan));

        Arriving(plan).IsReversible = true;
        Assert.ContainsSingle(TooShort(plan));

        Departing(plan).IsReversible = true;
        Assert.IsEmpty(TooShort(plan));
    }

    [TestMethod]
    public void TheRuleCanBeTurnedOff()
    {
        var plan = CreatePlan(5);
        TurnWithLocoAndWagons(plan);

        Assert.IsEmpty(TooShort(plan, new ValidationSettings { ValidateTurnarounds = false }));
    }

    [TestMethod]
    [DataRow(RunaroundMinutes - 1, 2)]
    [DataRow(RunaroundMinutes, 1)]
    public void AutomaticBuildingJoinsTrainsOnlyWithTheRequiredTurnaround(int turnaroundMinutes, int expectedSchedules)
    {
        var plan = CreatePlan(turnaroundMinutes);
        Departing(plan).Category = Arriving(plan).Category;

        Assert.HasCount(expectedSchedules, plan.BuildSchedulesAutomatically().Created);
        Assert.IsEmpty(TooShort(plan));
    }

    [TestMethod]
    public void AReturnTrainNeedsTheRunaroundUnlessTheTrainIsReversible()
    {
        var plan = CreatePlan(5, arrivingMinimum: 10);

        Assert.AreEqual(RunaroundMinutes, plan.TurnaroundForReturn(Arriving(plan)).Minutes);

        Arriving(plan).IsReversible = true;
        Assert.AreEqual(10, plan.TurnaroundForReturn(Arriving(plan)).Minutes);
    }

    [TestMethod]
    public void TheMinimumAndTheSettingAreKeptInThePlanFile()
    {
        var plan = CreatePlan(5, arrivingMinimum: 12);
        plan.Timetable.Settings.Validation.ValidateTurnarounds = false;

        var read = PlanFile.Read(PlanFile.Write(plan)).Timetable;

        Assert.AreEqual(12, read.TrainCategories.Single(c => c.Id == 1).MinimumTurnaroundMinutes);
        Assert.AreEqual(0, read.TrainCategories.Single(c => c.Id == 2).MinimumTurnaroundMinutes);
        Assert.IsFalse(read.Settings.Validation.ValidateTurnarounds);
    }
}
