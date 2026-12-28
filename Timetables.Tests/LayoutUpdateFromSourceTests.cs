using System.Text.Json;
using System.Text.Json.Nodes;
using Tellurian.Trains.Models.Timetables.Json;

namespace Tellurian.Trains.Models.Timetables.Tests;

// A layout drawing Tellby – Ytterby – Stenungsund, in Norway, as Module Draw writes its layout block: a new plan is made
// from it, and a newer revision of it is loaded into that plan.
[TestClass]
public class LayoutUpdateFromSourceTests
{
    private static readonly Guid LayoutDrawingId = Guid.Parse("30000000-0000-0000-0000-000000000003");

    private static LayoutDrawingContent LayoutDrawingLayout(int revision = 1, double secondDistance = 15, bool withYtterbyTrack2 = true)
    {
        var drawn = new LayoutDrawingContent
        {
            Layout = new Layout { Name = "Club meeting", SourceId = LayoutDrawingId, SourceRevision = revision },
            PreferredStandard = new ModuleStandard { ShortName = "FREMO H0", Scale = new Scale { Id = 4, ShortName = "H0" } },
        };
        var layout = drawn.Layout;
        var tellby = new Station(1, "Tellby", "Tby") { CountryCode = "NO", HasPassengerExchange = true, Layout = layout };
        tellby.Tracks.Add(new StationTrack(11, "1") { Station = tellby, IsMain = true });
        tellby.Tracks.Add(new StationTrack(12, "2") { Station = tellby });
        var ytterby = new Station(2, "Ytterby", "Yb") { CountryCode = "NO", Layout = layout };
        ytterby.Tracks.Add(new StationTrack(21, "1") { Station = ytterby, IsMain = true });
        if (withYtterbyTrack2) ytterby.Tracks.Add(new StationTrack(22, "2") { Station = ytterby });
        var stenungsund = new Station(3, "Stenungsund", "Snu") { CountryCode = "SE", Layout = layout };
        stenungsund.Tracks.Add(new StationTrack(31, "1") { Station = stenungsund, IsMain = true });
        layout.OperationLocations.Add(tellby);
        layout.OperationLocations.Add(ytterby);
        layout.OperationLocations.Add(stenungsund);
        layout.TrackStretches.Add(new TrackStretch(1, tellby, ytterby, 10) { Speed = 80, Layout = layout });
        layout.TrackStretches.Add(new TrackStretch(2, ytterby, stenungsund, secondDistance) { Speed = 80, Layout = layout });
        drawn.Modules.Add(new PlacedModule { Id = 1, Module = new Module { Name = "Tellby", OperationLocation = tellby, Tracks = tellby.Tracks } });
        drawn.Modules.Add(new PlacedModule { Id = 2, Module = new Module { Name = "Curve", Tracks = { new StationTrack(41, "1") } } });
        drawn.Lines.Add(new Line { Id = 1, Entries = [new() { ModuleId = 1 }, new() { ModuleId = 2, IsTurned = true }] });
        drawn.Joints.Add(new Joint { First = new(1, ExitSide.Right), Second = new(2, ExitSide.Right), NumberOfClamps = 4 });
        drawn.FitTolerances = new() { Joint = 1 };
        return drawn;
    }

    private static readonly Guid LinedLayoutDrawingId = Guid.Parse("30000000-0000-0000-0000-000000000004");

    /// <summary>
    /// A layout drawing whose stretch is worked out from its line: Tellby, a plain-line module and Ytterby, the stations
    /// 2000 mm long, no stretches of its own.
    /// </summary>
    private static LayoutDrawingContent LinedLayoutDrawing(int revision = 1, int speedLimit = 70, double plainLength = 1000)
    {
        var layout = new LayoutDrawingContent { Layout = new Layout { Name = "Lined", SourceId = LinedLayoutDrawingId, SourceRevision = revision } };
        var tellby = layout.Place(Drawn(new Module { Name = "Tellby", OperationLocation = new Station(0, "Tellby", "Tby") }, 2000));
        var plain = layout.Place(Drawn(new Module { Name = "Plain", SpeedLimit = speedLimit }, plainLength));
        var ytterby = layout.Place(Drawn(new Module { Name = "Ytterby", OperationLocation = new Station(0, "Ytterby", "Yb") }, 2000));
        layout.Add(new Line { Entries = [new() { ModuleId = tellby.Id }, new() { ModuleId = plain.Id }, new() { ModuleId = ytterby.Id }] });
        return layout;
    }

    private static Module Drawn(Module module, double length)
    {
        module.Drawing.MainPath = Tellurian.Trains.Models.Drawings.PathDrawing.Polyline([new(0, 0), new(length, 0)]);
        return module;
    }

    /// <summary>The layout as it comes out of a layout drawing file: written as Module Draw does and read back.</summary>
    private static Layout ReadFromFile(LayoutDrawingContent layout)
    {
        var file = new JsonObject
        {
            ["format"] = LayoutDrawingFile.Format,
            ["kind"] = LayoutDrawingFile.Kind, ["schemaVersion"] = 2,
            ["content"] = new JsonObject { ["layout"] = layout.ToBlock() },
        };
        return LayoutDrawingFile.ReadLayout(file.ToJsonString());
    }

    [TestMethod]
    public void ANewPlanTakesTheLocationsStretchesAndModulesOfTheLayoutDrawing()
    {
        var plan = PlanFactory.CreatePlan(ReadFromFile(LayoutDrawingLayout()), "en");

        Assert.AreEqual("Club meeting", plan.Name);
        var layout = plan.Layout;
        CollectionAssert.AreEqual(new[] { "Tby", "Yb", "Snu" }, layout.OperationLocations.Select(l => l.Signature).ToArray());
        Assert.IsTrue(layout.OperationLocations.All(l => ReferenceEquals(l.Layout, layout)));
        Assert.IsTrue(layout.OperationLocations.SelectMany(l => l.Tracks.Select(t => (l, t))).All(p => ReferenceEquals(p.t.Station, p.l)));
        Assert.HasCount(2, layout.TrackStretches);
        Assert.AreSame(layout.OperationLocations.First(), layout.TrackStretches.First().Start);
        CollectionAssert.AreEqual(new[] { "Tellby", "Curve" }, layout.Modules.Select(m => m.Title).ToArray());
        Assert.AreEqual(layout.OperationLocations.First().Id, layout.Modules.First().OperationLocationId);
        Assert.AreEqual("H0", layout.Scale!.ShortName);
        Assert.AreEqual("FREMO H0", layout.StandardName);
        Assert.AreEqual(LayoutDrawingId, layout.SourceId);
        Assert.AreEqual(1, layout.SourceRevision);
        Assert.AreEqual(4, plan.Timetable.Settings.Identity.ScaleId);
    }

    [TestMethod]
    public void EachStretchGetsARunningTimeFromItsDistanceAndSpeed()
    {
        var plan = PlanFactory.CreatePlan(LayoutDrawingLayout().ToLayout(), "en");

        foreach (var stretch in plan.Layout.TrackStretches)
        {
            Assert.IsFalse(stretch.IsTimeEntered);
            Assert.AreEqual(TrackStretchTiming.RunningMinutes(stretch, plan.Timetable.Settings.TimeAndSpeed), stretch.Time);
        }
        Assert.IsGreaterThan(plan.Layout.TrackStretches.First().Time, plan.Layout.TrackStretches.Last().Time, "the longer stretch takes longer");
    }

    [TestMethod]
    public void ANewPlanWorksOutItsTrackStretchesFromTheLines()
    {
        var plan = PlanFactory.CreatePlan(ReadFromFile(LinedLayoutDrawing()), "en");

        var stretch = plan.Layout.TrackStretches.Single();
        Assert.AreEqual("Tellby–Ytterby", stretch.ToString());
        Assert.AreEqual(3.0, stretch.Distance, 0.0005, "1 m from Tellby's middle, 1 m of plain line, 1 m to Ytterby's middle");
        Assert.AreEqual(70, stretch.Speed, "the only module with a speed limit");
        Assert.AreEqual(TrackStretchTiming.RunningMinutes(stretch, plan.Timetable.Settings.TimeAndSpeed), stretch.Time);
        Assert.HasCount(1, stretch.ModuleIds);
        Assert.IsFalse(stretch.IsDistanceEntered || stretch.IsSpeedEntered || stretch.IsTimeEntered);
    }

    [TestMethod]
    public void AReloadTakesTheTrackPlansWithTheIdsOfThePlan()
    {
        var plan = PlanFactory.CreatePlan(ReadFromFile(WithTracks(LinedLayoutDrawing(), isLinked: false)), "en");
        var tellby = plan.Layout.OperationLocations.Single(l => l.Signature == "Tby");
        var ytterby = plan.Layout.OperationLocations.Single(l => l.Signature == "Yb");
        var track = tellby.Tracks.Single();
        track.Id = 77;
        Assert.IsNull(TrackPlanOf(plan, tellby).IsReachable(track.Id, ytterby.Id), "not linked yet");

        plan.UpdateFromSource(ReadFromFile(WithTracks(LinedLayoutDrawing(revision: 2), isLinked: true)));

        Assert.IsTrue(TrackPlanOf(plan, tellby).IsReachable(track.Id, ytterby.Id));
        var read = PlanFile.Read(PlanFile.Write(plan));
        Assert.IsTrue(TrackPlanOf(read, tellby).IsReachable(track.Id, ytterby.Id), "kept in the plan file");
        Assert.IsTrue(read.Timetable.ToLayoutTopology().IsReachable(new(tellby.Id, track.Id, "1"), new(tellby.Id, ytterby.Id, 1)));
    }

    private static TrackPlan TrackPlanOf(Plan plan, OperationLocation location) => plan.Layout.TrackPlans.Single(p => p.LocationId == location.Id);

    /// <summary>The layout drawing with a track along each station, listed as track 1 and, when linked, drawn as that track.</summary>
    private static LayoutDrawingContent WithTracks(LayoutDrawingContent drawn, bool isLinked)
    {
        foreach (var module in drawn.Modules.Select(m => m.Module).Where(m => m.OperationLocation is not null))
        {
            var track = new StationTrack(module.OperationLocation!.Id * 10, "1");
            module.Tracks.Add(track);
            module.Drawing.TrackElements.Add(new Tellurian.Trains.Models.Drawings.FlexTrack { Id = 1, StationTrackId = isLinked ? track.Id : null, Path = module.Drawing.MainPath! });
            module.Drawing.Exits.Add(new() { Label = "L", Direction = ExitSide.Left, Pose = new(new(0, 0), new(180)) });
            module.Drawing.Exits.Add(new() { Label = "R", Direction = ExitSide.Right, Pose = new(new(2000, 0), new(0)) });
        }
        return drawn;
    }

    [TestMethod]
    public void AReloadTakesTheNewDistanceAndKeepsAnEnteredSpeed()
    {
        var plan = PlanFactory.CreatePlan(ReadFromFile(LinedLayoutDrawing()), "en");
        var stretch = plan.Layout.TrackStretches.Single();
        stretch.Speed = 50;
        stretch.IsSpeedEntered = true;

        plan.UpdateFromSource(ReadFromFile(LinedLayoutDrawing(revision: 2, speedLimit: 90, plainLength: 2000)));

        Assert.AreEqual(4.0, stretch.Distance, 0.0005);
        Assert.AreEqual(50, stretch.Speed, "the planner's speed");
        Assert.AreEqual(TrackStretchTiming.RunningMinutes(stretch, plan.Timetable.Settings.TimeAndSpeed), stretch.Time);
    }

    [TestMethod]
    public void ANewPlanKeepsWhatWasMeasuredAndTheOrderAlongTheLineThroughThePlanFile()
    {
        var plan = PlanFactory.CreatePlan(ReadFromFile(LinedLayoutDrawing()), "en");

        var read = PlanFile.Read(PlanFile.Write(plan));

        var stretch = read.Layout.TrackStretches.Single();
        Assert.AreEqual(3.0, stretch.MeasuredDistance!.Value, 0.0005);
        Assert.AreEqual(70, stretch.MeasuredSpeed);
        var leg = read.Layout.StretchLines.Single().Legs.Single();
        Assert.IsTrue(leg.Joins(stretch.StartId, stretch.EndId));
        Assert.IsTrue(read.Timetable.CanSuggestTimetableStretches);
    }

    [TestMethod]
    public void AReloadTakesWhatWasMeasuredAlsoWhenTheValuesInUseWereEntered()
    {
        var plan = PlanFactory.CreatePlan(ReadFromFile(LinedLayoutDrawing()), "en");
        var stretch = plan.Layout.TrackStretches.Single();
        stretch.Distance = 12;
        stretch.IsDistanceEntered = true;
        stretch.Speed = 50;
        stretch.IsSpeedEntered = true;

        plan.UpdateFromSource(ReadFromFile(LinedLayoutDrawing(revision: 2, speedLimit: 90, plainLength: 2000)));

        Assert.AreEqual(12, stretch.Distance, 0.0005, "the planner's distance");
        Assert.AreEqual(4.0, stretch.MeasuredDistance!.Value, 0.0005);
        Assert.AreEqual(90, stretch.MeasuredSpeed);
        Assert.IsTrue(plan.Layout.StretchLines.Single().Legs.Single().Joins(stretch.StartId, stretch.EndId));
    }

    [TestMethod]
    public void AReloadTakesTheModulesSpeedWhenNoneWasEntered()
    {
        var plan = PlanFactory.CreatePlan(ReadFromFile(LinedLayoutDrawing()), "en");

        plan.UpdateFromSource(ReadFromFile(LinedLayoutDrawing(revision: 2, speedLimit: 90)));

        Assert.AreEqual(90, plan.Layout.TrackStretches.Single().Speed);
    }

    [TestMethod]
    public void TheDefaultCountryIsTheOneMostLocationsAreIn()
    {
        var plan = PlanFactory.CreatePlan(LayoutDrawingLayout().ToLayout(), "sv");

        var norway = Country.ByCountryCode("NO")!;
        var sweden = Country.ByCountryCode("SE")!;
        Assert.AreEqual(norway.Id, plan.Timetable.Settings.Identity.DefaultCountryId);
        Assert.IsTrue(plan.Layout.Countries.Any(c => c.Id == norway.Id));
        Assert.IsTrue(plan.Layout.Countries.Any(c => c.Id == sweden.Id), "every country a location is in is in the catalogue");
    }

    [TestMethod]
    public void WithoutCountriesTheLanguageGivesTheDefaultCountryAndTheNameIsGiven()
    {
        var drawn = LayoutDrawingLayout();
        drawn.Layout.Name = string.Empty;
        foreach (var location in drawn.Layout.OperationLocations) location.CountryCode = null;

        var plan = PlanFactory.CreatePlan(drawn.ToLayout(), "da", "Ny plan");

        Assert.AreEqual(Country.ByLanguage("da").Id, plan.Timetable.Settings.Identity.DefaultCountryId);
        Assert.AreEqual("Ny plan", plan.Name);
    }

    [TestMethod]
    public void ANewPlanFromALayoutDrawingSurvivesThePlanFile()
    {
        var plan = PlanFactory.CreatePlan(ReadFromFile(LayoutDrawingLayout()), "en");

        var read = PlanFile.Read(PlanFile.Write(plan));

        PlanFingerprint.AssertSame(PlanFingerprint.Of(plan), PlanFingerprint.Of(read));
        Assert.AreEqual(LayoutDrawingId, read.Layout.SourceId);
        Assert.HasCount(2, read.Layout.Modules);
        Assert.AreEqual(read.Layout.OperationLocations.First().Id, read.Layout.Modules.First().OperationLocationId);
    }

    [TestMethod]
    public void ThePlanFileHasNoDrawings()
    {
        var plan = PlanFactory.CreatePlan(ReadFromFile(LayoutDrawingLayout()), "en");

        var layout = JsonNode.Parse(PlanFile.Write(plan))!["plan"]!["timetable"]!["layout"]!.AsObject();

        foreach (var drawn in new[] { "lines", "joints", "endProfiles", "standards", "overrides", "fitTolerances", "preferredStandard" })
            Assert.IsFalse(layout.ContainsKey(drawn), drawn);
        Assert.IsNull(layout["modules"]![0]!["module"], "a module without its drawing");
        Assert.AreEqual("Tellby", layout["modules"]![0]!["title"]!.GetValue<string>());
        Assert.AreEqual("H0", layout["scale"]!["shortName"]!.GetValue<string>());
    }

    [TestMethod]
    public void ANewerRevisionTakesTheModules()
    {
        var plan = PlanFactory.CreatePlan(LayoutDrawingLayout().ToLayout(), "en");
        var newer = LayoutDrawingLayout(revision: 2);
        newer.Modules.Last().Module.Name = "Bend";

        plan.UpdateFromSource(ReadFromFile(newer));

        CollectionAssert.AreEqual(new[] { "Tellby", "Bend" }, plan.Layout.Modules.Select(m => m.Title).ToArray());
    }

    [TestMethod]
    public void AnUnchangedLayoutDrawingChangesNothing()
    {
        var plan = PlanFactory.CreatePlan(LayoutDrawingLayout().ToLayout(), "en");

        var update = plan.UpdateFromSource(LayoutDrawingLayout().ToLayout());

        Assert.IsTrue(update.IsUnchanged, string.Join("; ", update.Comparison.Changes.Select(c => $"{c.Kind} {c.Location?.Signature} {c.Track?.Designation} [{string.Join(',', c.Properties)}]")));
        Assert.IsEmpty(update.Applied);
    }

    [TestMethod]
    public void ANewerRevisionTakesTheDistancesAndLeavesTheRestToConfirm()
    {
        var plan = PlanFactory.CreatePlan(LayoutDrawingLayout().ToLayout(), "en");
        var stretch = plan.Layout.TrackStretches.Last();
        var timeBefore = stretch.Time;

        var update = plan.UpdateFromSource(ReadFromFile(LayoutDrawingLayout(revision: 2, secondDistance: 30, withYtterbyTrack2: false)));

        Assert.AreEqual(30, stretch.Distance, 0.0005);
        Assert.IsGreaterThan(timeBefore, stretch.Time);
        Assert.AreEqual(2, plan.Layout.SourceRevision);
        Assert.IsTrue(update.Applied.Any(c => c.Kind == LayoutChangeKind.StretchChanged));
        Assert.AreEqual(LayoutChangeKind.TrackRemoved, update.ToConfirm.Single().Kind);
        Assert.IsEmpty(update.Manual);
        Assert.HasCount(2, plan.Layout.OperationLocations.Single(l => l.Signature == "Yb").Tracks, "a removed track waits for the planner");
    }

    [TestMethod]
    public void AfterAConfirmedChangeComparingAgainLeavesOnlyWhatIsLeft()
    {
        var plan = PlanFactory.CreatePlan(LayoutDrawingLayout().ToLayout(), "en");
        var newer = LayoutDrawingLayout(revision: 2, withYtterbyTrack2: false).ToLayout();
        var update = plan.UpdateFromSource(newer);

        Assert.IsTrue(plan.ApplyChange(update.ToConfirm.Single()).IsAllowed);
        var again = plan.UpdateFromSource(newer);

        Assert.IsTrue(again.IsUnchanged, "the newer layout is only read, so it can be compared again");
        Assert.HasCount(1, newer.OperationLocations.Single(l => l.Signature == "Yb").Tracks, "the newer layout is left as it was");
    }
}
