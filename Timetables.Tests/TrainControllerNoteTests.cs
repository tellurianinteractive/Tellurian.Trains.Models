using System.Globalization;

namespace Tellurian.Trains.Models.Timetables.Tests;

/// <summary>
/// The loco driver's notes to report to the train controller and to ask for permission to run on, along the branch of
/// <see cref="TrainControllerBranch"/>, with the controller at a desk of its own and sitting at the junction.
/// </summary>
[TestClass]
public class TrainControllerNoteTests
{
    private static readonly SessionsSettings Settings = SessionsSettings.UseSessions(14);

    [TestInitialize]
    public void UseInvariantCulture()
    {
        CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
    }

    private static string[] Notes(Train train, OperationLocation location) =>
        [.. TrainControllerBranch.CallAt(train, location).TrainControllerNotes.Select(Describe)];

    private static string Describe(ICallNote note) =>
        $"{(note.IsForArrival ? "arr" : "dep")}: {note.ToText}";

    [TestMethod]
    public void TheDriverAsksBeforeRunningOntoTheBranchFromTheJunction()
    {
        var branch = TrainControllerBranch.Create();

        Assert.AreSequenceEqual(new[] { "dep: Ask the train controller (☎ 12) for permission to run to Bravo." }, Notes(branch.Down, branch.Juliet));
        Assert.IsEmpty(Notes(branch.Down, branch.Mike));
    }

    [TestMethod]
    public void AtAStopTheDriverReportsArrivalAndAsksToRunToTheNextLocationOfTheController()
    {
        var branch = TrainControllerBranch.Create();

        Assert.AreSequenceEqual(
            new[] { "arr: Report arrival to the train controller (☎ 12).", "dep: Ask the train controller (☎ 12) for permission to run to Charlie." },
            Notes(branch.Down, branch.Bravo));
    }

    [TestMethod]
    public void RunningThroughTheDriverReportsPassingAndAsksInOneCall()
    {
        var branch = TrainControllerBranch.Create();

        Assert.AreSequenceEqual(
            new[] { "dep: Report passing and ask the train controller (☎ 12) for permission to run to Echo." },
            Notes(branch.Down, branch.Charlie));
    }

    [TestMethod]
    public void AtTheDestinationTheDriverReportsArrival()
    {
        var branch = TrainControllerBranch.Create();

        Assert.AreSequenceEqual(new[] { "arr: Report arrival to the train controller (☎ 12)." }, Notes(branch.Down, branch.Echo));
    }

    [TestMethod]
    public void AtTheOriginTheDriverAsksForPermission()
    {
        var branch = TrainControllerBranch.Create();

        Assert.AreSequenceEqual(new[] { "dep: Ask the train controller (☎ 12) for permission to run to Charlie." }, Notes(branch.Up, branch.Echo));
    }

    [TestMethod]
    public void OffTheBranchTheDriverAsksForTheStationWhereTheBranchEnds()
    {
        var branch = TrainControllerBranch.Create();

        Assert.AreSequenceEqual(
            new[] { "dep: Report passing and ask the train controller (☎ 12) for permission to run to Juliet." },
            Notes(branch.Up, branch.Bravo));
    }

    [TestMethod]
    public void AtTheJunctionTheDriverReportsArrivalFromTheBranch()
    {
        var branch = TrainControllerBranch.Create();

        Assert.AreSequenceEqual(new[] { "arr: Report arrival to the train controller (☎ 12)." }, Notes(branch.Up, branch.Juliet));
    }

    [TestMethod]
    public void RunningThroughTheJunctionOffTheBranchTheDriverReportsPassing()
    {
        var branch = TrainControllerBranch.Create(withTrains: false);
        var train = branch.Run(3, (branch.Bravo, 0, 0), (branch.Juliet, 10, 10), (branch.Mike, 20, 20));

        Assert.AreSequenceEqual(new[] { "dep: Report passing to the train controller (☎ 12)." }, Notes(train, branch.Juliet));
    }

    [TestMethod]
    public void AControllerSittingAtTheJunctionClearsTrainsThereAsItsDispatcher()
    {
        var branch = TrainControllerBranch.Create();
        branch.Timetable.SetStation(branch.Zulu, branch.Juliet);
        branch.Zulu.PhoneNumber = null;

        Assert.IsEmpty(Notes(branch.Down, branch.Juliet));
        Assert.IsEmpty(Notes(branch.Up, branch.Juliet));
        Assert.AreSequenceEqual(
            new[] { "arr: Report arrival to the train controller (☎ 10).", "dep: Ask the train controller (☎ 10) for permission to run to Charlie." },
            Notes(branch.Down, branch.Bravo),
            "On the branch itself the driver still rings, on the junction's number.");
    }

    [TestMethod]
    public void WithoutANumberTheNotesSayNone()
    {
        var branch = TrainControllerBranch.Create();
        branch.Zulu.PhoneNumber = null;

        Assert.AreSequenceEqual(
            new[] { "arr: Report arrival to the train controller.", "dep: Ask the train controller for permission to run to Charlie." },
            Notes(branch.Down, branch.Bravo));
        Assert.AreSequenceEqual(new[] { "dep: Report passing and ask the train controller for permission to run to Echo." }, Notes(branch.Down, branch.Charlie));
        var train = branch.Run(3, (branch.Bravo, 0, 0), (branch.Juliet, 10, 10), (branch.Mike, 20, 20));
        Assert.AreSequenceEqual(new[] { "dep: Report passing to the train controller." }, Notes(train, branch.Juliet));
    }

    [TestMethod]
    public void WithoutATrainControllerThereAreNoNotes()
    {
        var branch = TrainControllerBranch.Create(withController: false);

        Assert.IsTrue(branch.Down.Calls.All(call => !call.TrainControllerNotes.Any()));
    }

    [TestMethod]
    public void TheNotesAreTheDriversAndHoldWheneverTheTrainRuns()
    {
        var branch = TrainControllerBranch.Create();
        var call = TrainControllerBranch.CallAt(branch.Down, branch.Bravo);

        var driver = call.DriverNotes(Sessions.All, Settings).OfType<GeneratedNote>().Where(IsTrainControllerNote).ToList();

        Assert.HasCount(2, driver);
        Assert.IsTrue(driver.All(note => note.Sessions is null));
        Assert.IsFalse(call.StationNotes(Sessions.All, Settings).OfType<GeneratedNote>().Any(IsTrainControllerNote),
            "Nobody is on duty there to read a station list.");
    }

    [TestMethod]
    public void TheLocationTheTrainMayRunToIsEmphasised()
    {
        var branch = TrainControllerBranch.Create();
        var note = TrainControllerBranch.CallAt(branch.Down, branch.Bravo).TrainControllerNotes.Last();

        Assert.Contains("""<b class="value">Charlie</b>""", note.ToHtml.Value);
        Assert.DoesNotContain("""<b class="value">12</b>""", note.ToHtml.Value);
    }

    [TestMethod]
    [DataRow("de", "Fahrerlaubnis bis Charlie beim Zugleiter (☎ 12) einholen.")]
    [DataRow("sv", "Begär tillstånd av fjärrtågklareraren (☎ 12) att köra till Charlie.")]
    [DataRow("da", "Bed toglederen (☎ 12) om tilladelse til at køre til Charlie.")]
    [DataRow("nb", "Be toglederen (☎ 12) om tillatelse til å kjøre til Charlie.")]
    public void TheNoteIsWordedInEachLanguage(string language, string expected)
    {
        var branch = TrainControllerBranch.Create();
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);

        Assert.AreEqual(expected, TrainControllerBranch.CallAt(branch.Down, branch.Bravo).TrainControllerNotes.Last().ToText);
    }

    private static bool IsTrainControllerNote(GeneratedNote note) =>
        note is ReportArrivalToTrainControllerNote or AskTrainControllerForPermissionNote or ReportPassingAndAskTrainControllerNote or ReportPassingToTrainControllerNote;
}
