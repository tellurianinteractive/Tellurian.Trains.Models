using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Models.Drawings.Tests;

/// <summary>The track plan a layout drawing gives a location: which of its tracks lead to which line.</summary>
[TestClass]
public sealed class TrackPlanTests
{
    private const double Length = 3000;
    private const double Spacing = 50;
    private const int Main = 11;
    private const int Loop = 12;
    private const int Siding = 13;

    [TestMethod]
    public void ALoopIsReachedFromBothSidesAndASidingFromOne()
    {
        var (plan, west, east) = PlanOf(
            Track(Main, new(0, 0), new(Length, 0)),
            Track(Loop, new(500, 0), new(800, Spacing), new(2200, Spacing), new(2500, 0)),
            Track(Siding, new(600, 0), new(900, -Spacing), new(1500, -Spacing)));

        Assert.IsTrue(plan.IsReachable(Main, west));
        Assert.IsTrue(plan.IsReachable(Main, east));
        Assert.IsTrue(plan.IsThrough(Loop, west, east));
        Assert.IsTrue(plan.IsReachable(Siding, west));
        Assert.IsFalse(plan.IsReachable(Siding, east), "only by turning back");
        Assert.IsFalse(plan.IsThrough(Siding, west, east));
        Assert.IsNull(plan.IsReachable(99, west), "not linked in the drawing");
    }

    [TestMethod]
    public void TheWayInToOtherTracksIsNotPartOfATrackDrawnFromEndToEnd()
    {
        var (plan, _, _) = PlanOf(
            Track(Main, new(0, 0), new(Length, 0)),
            Track(Loop, new(500, 0), new(800, Spacing), new(2200, Spacing), new(2500, 0)));

        Assert.AreEqual(2000, plan.Segments.Single(s => s.StationTrackId == Main).Length, Precision);
        Assert.HasCount(2, plan.Segments.Where(s => s.StationTrackId is null).ToList(), "the parts outside the loop's points");
        Assert.AreEqual(Spacing, plan.Segments.Single(s => s.StationTrackId == Loop).Y, Precision);
    }

    [TestMethod]
    [DataRow(null, false, false, DisplayName = "flat crossing")]
    [DataRow(false, true, false, DisplayName = "single slip")]
    [DataRow(true, true, true, DisplayName = "double slip")]
    public void ACrossingIsChangedOnlyThroughItsSlips(bool? isDouble, bool isWestReached, bool isEastReached)
    {
        // The second track crosses the main track in the middle, rising from left to right.
        var (plan, west, east) = PlanOf(drawing =>
            {
                if (isDouble is bool both) drawing.CrossingSlips.Add(new() { At = new(1500, 0), Toward = 95, IsDouble = both });
            },
            Track(Main, new(0, 0), new(Length, 0)),
            Track(Loop, new(1000, -88), new(1500, 0), new(2000, 88)));

        Assert.AreEqual(isWestReached, plan.IsReachable(Loop, west));
        Assert.AreEqual(isEastReached, plan.IsReachable(Loop, east));
    }

    [TestMethod]
    public void AtADoubleTrackExitTheTracksAreCountedFromTheLeftOfATrainLeaving()
    {
        var (plan, west, east) = PlanOf(
            Track(Main, new(0, Spacing), new(Length, Spacing)),
            Track(Loop, new(0, 0), new(Length, 0)));

        Assert.IsTrue(plan.IsReachable(Main, east, trackFromLeft: 1));
        Assert.IsFalse(plan.IsReachable(Main, east, trackFromLeft: 2));
        Assert.IsTrue(plan.IsReachable(Main, west, trackFromLeft: 2));
        Assert.IsTrue(plan.IsReachable(Loop, west, trackFromLeft: 1));
    }

    [TestMethod]
    public void ATrackThatEndsBesideTheEndProfilesTracksDoesNotLeadToTheNeighbour()
    {
        var profile = new EndProfile { Id = Guid.NewGuid(), Designation = "Single", Scale = "H0", Tracks = [new() { Offset = 0, Gauges = [16.5] }] };
        var (plan, _, east) = PlanOf(drawing => drawing.Exits.ForEach(exit => exit.EndProfile = new(profile.Id, profile.Designation)), profile,
            Track(Main, new(0, 0), new(Length, 0)),
            Track(Loop, new(0, Spacing), new(Length, Spacing)));

        Assert.IsTrue(plan.IsReachable(Main, east));
        Assert.IsFalse(plan.IsReachable(Loop, east));
    }

    [TestMethod]
    public void ACurvedLocationIsLaidOutStraight()
    {
        const double radius = 2000;
        const double angle = 45;
        var main = new CurvedTrack { StationTrackId = Main, Start = Pose.Origin, Radius = radius, Angle = angle };
        var inner = new CurvedTrack { StationTrackId = Loop, Start = new(new(0, Spacing), Angle.Zero), Radius = radius - Spacing, Angle = angle };
        var layout = new LayoutDrawingContent();
        var module = new Module { Id = Guid.NewGuid(), Name = "Curve", OperationLocation = new Station(0, "Curve", "C") };
        module.Drawing.TrackElements.AddRange([main, inner]);
        module.Drawing.MainPath = PathDrawing.From(new PathBuilder(Pose.Origin).Curve(radius, angle).Build());
        module.Drawing.Exits.Add(new() { Label = "L", Direction = ExitSide.Left, Pose = new(Point.Origin, Angle.Half) });
        module.Drawing.Exits.Add(new() { Label = "R", Direction = ExitSide.Right, Pose = main.Routes()[0].EndPose });

        layout.Place(module);

        var plan = layout.ToLayout().TrackPlans.Single();

        Assert.AreEqual(0, plan.Segments.Single(s => s.StationTrackId == Main).Y, 1);
        Assert.AreEqual(Spacing, plan.Segments.Single(s => s.StationTrackId == Loop).Y, 1);
    }

    private static FlexTrack Track(int stationTrackId, params Point[] points) => new() { StationTrackId = stationTrackId, Path = PathDrawing.Polyline(points) };

    private static (TrackPlan Plan, int West, int East) PlanOf(params TrackElement[] elements) => PlanOf(_ => { }, elements);

    private static (TrackPlan Plan, int West, int East) PlanOf(Action<ModuleDrawing> change, params TrackElement[] elements) => PlanOf(change, null, elements);

    /// <summary>The plan of a station with these tracks, between Aby on its left and Cby on its right, as the planner reads it.</summary>
    private static (TrackPlan Plan, int West, int East) PlanOf(Action<ModuleDrawing> change, EndProfile? profile, params TrackElement[] elements)
    {
        var layout = new LayoutDrawingContent();
        if (profile is not null) layout.Include(profile);
        var module = Station("Bby");
        module.Drawing.TrackElements.AddRange(elements);
        change(module.Drawing);
        var (a, b, c) = (layout.Place(Station("Aby")), layout.Place(module), layout.Place(Station("Cby")));
        layout.Add(new Line { Entries = [new() { ModuleId = a.Id }, new() { ModuleId = b.Id }, new() { ModuleId = c.Id }] });
        var read = layout.ToLayout();
        int IdOf(string name) => read.OperationLocations.Single(l => l.Name == name).Id;
        return (read.TrackPlans.Single(p => p.LocationId == IdOf("Bby")), IdOf("Aby"), IdOf("Cby"));
    }

    private static Module Station(string name)
    {
        const double width = 400;
        var module = new Module { Id = Guid.NewGuid(), Name = name, OperationLocation = new Station(0, name, name[..1]) };
        var (left, right) = (new Pose(new(0, 0), Angle.Half), new Pose(new(Length, 0), Angle.Zero));
        module.Drawing.EndPlates.Add(new() { Id = 1, Pose = left, Width = width });
        module.Drawing.EndPlates.Add(new() { Id = 2, Pose = right, Width = width });
        module.Drawing.Exits.Add(new() { Label = "L", Direction = ExitSide.Left, PlateId = 1, Pose = left });
        module.Drawing.Exits.Add(new() { Label = "R", Direction = ExitSide.Right, PlateId = 2, Pose = right });
        return module;
    }
}
