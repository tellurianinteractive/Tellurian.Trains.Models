namespace Tellurian.Trains.Models.Timetables.Tests;

/// <summary>
/// Who has to agree on each part of a train's run on a branch worked by a train controller: Mike — Juliet (manned
/// junction) — Bravo — Charlie — Echo, the last three worked by the train controller Zulu (see
/// <see cref="TrainControllerBranch"/>).
/// </summary>
[TestClass]
public class TrainControllerDispatchLegTests
{
    private static string Describe(DispatchLeg leg) =>
        $"{leg.From.OperationLocation.Signature}-{leg.To.OperationLocation.Signature} {leg.Kind} {Worker(leg.FromDispatcher, leg.FromController)}/{Worker(leg.ToDispatcher, leg.ToController)}";

    private static string Worker(Station? dispatcher, TrainController? controller) =>
        (dispatcher?.Signature, controller?.Name) switch
        {
            (null, null) => "-",
            (null, { } name) => name,
            ({ } signature, null) => signature,
            ({ } signature, { } name) => $"{name}@{signature}",
        };

    private static string[] Legs(Train train) => [.. train.DispatchLegs.Select(Describe)];

    private const string Zulu = "Zugleiter Nebenbahn";

    [TestMethod]
    public void EveryLocationOfTheControllerEndsALegAndTheJunctionIsAgreedWithTheController()
    {
        var branch = TrainControllerBranch.Create();

        CollectionAssert.AreEqual(
            new[]
            {
                "M-J BetweenDispatchers M/J",
                $"J-B BetweenDispatchers J/{Zulu}",
                $"B-C TrainController {Zulu}/{Zulu}",
                $"C-E TrainController {Zulu}/{Zulu}",
            },
            Legs(branch.Down));
    }

    [TestMethod]
    public void ATrainComingOffTheLineIsAgreedBetweenTheControllerAndTheJunction()
    {
        var branch = TrainControllerBranch.Create();

        CollectionAssert.AreEqual(
            new[]
            {
                $"E-C TrainController {Zulu}/{Zulu}",
                $"C-B TrainController {Zulu}/{Zulu}",
                $"B-J BetweenDispatchers {Zulu}/J",
                "J-M BetweenDispatchers J/M",
            },
            Legs(branch.Up));
    }

    [TestMethod]
    public void AControllerSittingAtTheJunctionClearsTheJunctionLegAlone()
    {
        var branch = TrainControllerBranch.Create();
        Assert.IsTrue(branch.Timetable.SetStation(branch.Zulu, branch.Juliet));

        CollectionAssert.AreEqual(
            new[]
            {
                "M-J BetweenDispatchers M/J",
                $"J-B TrainController J/{Zulu}@J",
                $"B-C TrainController {Zulu}@J/{Zulu}@J",
                $"C-E TrainController {Zulu}@J/{Zulu}@J",
            },
            Legs(branch.Down));
    }

    [TestMethod]
    public void AControllerSittingElsewhereAgreesOnTheJunctionLegAsItsStation()
    {
        var branch = TrainControllerBranch.Create();
        Assert.IsTrue(branch.Timetable.SetStation(branch.Zulu, branch.Mike));

        CollectionAssert.AreEqual(
            new[]
            {
                "M-J BetweenDispatchers M/J",
                $"J-B BetweenDispatchers J/{Zulu}@M",
                $"B-C TrainController {Zulu}@M/{Zulu}@M",
                $"C-E TrainController {Zulu}@M/{Zulu}@M",
            },
            Legs(branch.Down));
    }

    [TestMethod]
    public void AHaltOnTheLineIsPartOfTheLegAcrossIt()
    {
        OperationLocation halt = new OtherLocation(6, "Hotel", "H");
        var branch = TrainControllerBranch.Create(withTrains: false, inserted: (halt, After: 2));
        var train = branch.Run(1, (branch.Juliet, 0, 0), (branch.Bravo, 10, 12), (halt, 15, 15), (branch.Charlie, 20, 20));

        CollectionAssert.AreEqual(
            new[]
            {
                $"J-B BetweenDispatchers J/{Zulu}",
                $"B-C TrainController {Zulu}/{Zulu}",
            },
            Legs(train));
    }

    [TestMethod]
    public void WithoutTrainControllersTheLegsAreAsBefore()
    {
        var branch = TrainControllerBranch.Create(withController: false);

        Assert.IsTrue(branch.Down.DispatchLegs.All(leg => leg.FromController is null && leg.ToController is null));
        Assert.IsFalse(branch.Down.DispatchLegs.Any(leg => leg.Kind == DispatchLegKind.TrainController));
    }
}
