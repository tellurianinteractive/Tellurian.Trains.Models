using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Models.Drawings.Tests;

/// <summary>
/// Joints where an end has no end profile (an internal end plate, or an end profile not given yet) are checked by how the
/// tracks line up (<see cref="TrackAlignment"/>), and marked purple when they do; and the gauges of drawn tracks.
/// </summary>
[TestClass]
public sealed class TrackAlignmentTests
{
    private const double ModuleLength = 1000;
    private const double PlateWidth = 500;

    private static readonly EndProfile SingleTrack = Profile("Single", 0);
    private static readonly double[] DoubleTrack46 = [-23, 23];

    [TestMethod]
    public void AnEndWithoutEndProfileMeetingASingleTrackProfileIsAligned()
    {
        var plan = Plan();
        var s1 = Straight(plan, "s1", [0], withoutRightProfile: true);
        var s2 = Straight(plan, "s2", [0]);

        var joint = Joined(plan, s1, s2);

        Assert.IsNull(joint.Fit);
        Assert.IsTrue(joint.Alignment!.IsAligned);
        Assert.AreEqual(JointMarker.TracksAligned, joint.Marker);
    }

    [TestMethod]
    public void DoubleTrackMustKeepItsDistanceCentreToCentre()
    {
        var plan = Plan();
        var s1 = Straight(plan, "s1", DoubleTrack46, withoutRightProfile: true);
        var s2 = Straight(plan, "s2", DoubleTrack46, withoutLeftProfile: true, withoutRightProfile: true);
        var s3 = Straight(plan, "s3", [-28.5, 28.5], withoutLeftProfile: true);
        var line = plan.Layout.Add(new Line { Entries = [Entry(s1), Entry(s2), Entry(s3)] });
        plan.Anchors.Add(new() { LineId = line.Id, ModuleId = s1.Id });

        var placement = plan.Placement();

        Assert.AreEqual(JointMarker.TracksAligned, placement.Joints[0].Marker, "46 mm c/c meets 46 mm c/c.");
        Assert.AreEqual(JointMarker.TracksNotAligned, placement.Joints[1].Marker, "46 mm c/c doesn't meet 57 mm c/c.");
        Assert.AreEqual(2, placement.Joints[1].Alignment!.TracksAtFirst);
        Assert.AreEqual(5.5, placement.Joints[1].Alignment!.LargestOffset, Precision);
        Assert.Contains(new LineProblem(LineProblemCode.JointTracksDoNotAlign, s2.Id, ExitPlace.Right), placement.Problems);
    }

    [TestMethod]
    public void TracksMustBeAsMany()
    {
        var plan = Plan();
        var s1 = Straight(plan, "s1", DoubleTrack46, withoutRightProfile: true);
        var s2 = Straight(plan, "s2", [0]);

        var alignment = Joined(plan, s1, s2).Alignment!;

        Assert.IsFalse(alignment.IsAligned);
        Assert.AreEqual(2, alignment.TracksAtFirst);
        Assert.AreEqual(1, alignment.TracksAtSecond);
    }

    // Tracks are always square to the end plate: one drawn a little off, as in an imported drawing, isn't a difference.
    [TestMethod]
    public void TheAngleATrackIsDrawnAtDoesNotMatter()
    {
        var plan = Plan();
        var alignment = Joined(plan, Oblique(plan, "s1", angleAtRight: 3), Oblique(plan, "s2", angleAtLeft: 0)).Alignment!;

        Assert.IsTrue(alignment.IsAligned);
        Assert.AreEqual(3, alignment.LargestAngle, Precision, "It is still told.");
    }

    [TestMethod]
    public void TheGaugeMustBeTheSameWhenItIsStated()
    {
        var plan = Plan();
        var narrow = Straight(plan, "narrow", [0], withoutRightProfile: true);
        narrow.Module.Drawing.TrackElements[0].Gauges = [12];
        Assert.AreEqual(JointMarker.TracksNotAligned, Joined(plan, narrow, Straight(plan, "s2", [0])).Marker);

        var other = Plan();
        var mixed = Straight(other, "mixed", [0], withoutRightProfile: true);
        mixed.Module.Drawing.TrackElements[0].Gauges = [16.5, 12];
        Assert.AreEqual(JointMarker.TracksAligned, Joined(other, mixed, Straight(other, "s2", [0])).Marker);
    }

    // A track isn't always in the middle of its end profile or end plate: the tracks meet, and the end plates are offset sideways.
    [TestMethod]
    public void ModulesAreJoinedWithTheirTracksInLine()
    {
        var plan = Plan();
        var offCentre = Profile("1F480", -100);
        plan.Layout.Include(offCentre);
        var first = Straight(plan, "first", [0]);
        first.Module.Drawing.Exits[1].EndProfile = new(offCentre.Id, offCentre.Designation);
        var centred = Straight(plan, "centred", [0]);
        var bare = Straight(plan, "bare", [60], withoutLeftProfile: true);
        var line = plan.Layout.Add(new Line { Entries = [Entry(first), Entry(centred)] });
        plan.Anchors.Add(new() { LineId = line.Id, ModuleId = first.Id });

        // The track is 100 mm to the left in the end view, which is to the right of the heading.
        Assert.IsTrue(plan.Placement().Find(centred.Id)!.Pose.Position.IsCloseTo(new(ModuleLength, -100)));

        line.Entries = [Entry(first), Entry(bare)];
        var placement = plan.Placement();
        Assert.IsTrue(placement.Find(bare.Id)!.Pose.Position.IsCloseTo(new(ModuleLength, -160)));
        Assert.AreEqual(JointMarker.TracksAligned, placement.Joints.Single().Marker);
    }

    [TestMethod]
    public void AnInternalPlateNeedsNoEndProfile()
    {
        var drawing = Drawing([0], SingleTrack, null);
        Assert.HasCount(1, drawing.PlatesWithoutEndProfile(), "the right plate's exit has no end profile");

        drawing.EndPlates[1].IsInternal = true;

        Assert.IsEmpty(drawing.PlatesWithoutEndProfile());
    }

    [TestMethod]
    public void AnExitWithoutEndProfileAndAnInternalPlateAreReadBack()
    {
        var module = new Module { Id = Guid.NewGuid(), Name = "Idån", Drawing = Drawing([0], SingleTrack, null) };
        module.Drawing.EndPlates[1].IsInternal = true;
        module.Drawing.TrackElements[0].Gauges = [16.5, 12];

        var json = DrawingFileSerializer.Serialize(ModuleFileContent.Create(module, id => id == SingleTrack.Id ? SingleTrack : null));
        var read = DrawingFileSerializer.DeserializeModule(json).Module.Drawing;

        Assert.IsNull(read.Exits[1].EndProfile);
        Assert.IsTrue(read.EndPlates[1].IsInternal);
        Assert.IsFalse(read.EndPlates[0].IsInternal);
        CollectionAssert.AreEqual(new[] { 16.5, 12 }, read.TrackElements[0].Gauges);
        Assert.DoesNotContain("\"endProfile\": null", json);
    }

    [TestMethod]
    public void GaugesSayWhetherATrackIsNarrowOrMixed()
    {
        var h0 = new Scale { ShortName = "H0", Denominator = 87 };
        var standard = Track();
        var narrow = Track(12);
        var mixed = Track(16.5, 12);
        var legacy = Track();
        legacy.IsNarrowGauge = true;

        Assert.IsFalse(TrackGauges.IsNarrow(standard, h0));
        Assert.IsTrue(TrackGauges.IsNarrow(narrow, h0));
        Assert.IsFalse(TrackGauges.IsNarrow(mixed, h0));
        Assert.IsTrue(TrackGauges.IsMixed(mixed));
        Assert.IsTrue(TrackGauges.IsNarrow(legacy, h0));
        CollectionAssert.AreEqual(new[] { 12.0 }, TrackGauges.EffectiveGauges(legacy, h0).ToArray(), "Read as H0m, the scale's first narrow gauge.");
        Assert.IsEmpty(TrackGauges.EffectiveGauges(standard, h0));
        Assert.AreEqual(16.5, TrackGauges.Standard(h0));

        static StraightTrack Track(params double[] gauges) =>
            new() { Start = Pose.Origin, Length = 100, Gauges = gauges.Length == 0 ? null : [.. gauges] };
    }

    private static JointCheck Joined(LayoutDrawing plan, PlacedModule first, PlacedModule second)
    {
        var line = plan.Layout.Add(new Line { Entries = [Entry(first), Entry(second)] });
        plan.Anchors.Add(new() { LineId = line.Id, ModuleId = first.Id });
        return plan.Placement().Joints.Single();
    }

    private static LayoutDrawing Plan()
    {
        var layout = new LayoutDrawingContent();
        layout.Include(SingleTrack);
        var locality = new LocalityDrawing { Id = Guid.NewGuid(), Name = "Hall", Outline = PathDrawing.Rectangle(20000, 10000, Transform.Identity) };
        return new LayoutDrawing { Id = Guid.NewGuid(), Name = "Plan", Locality = locality, Layout = layout };
    }

    private static LineEntry Entry(PlacedModule module) => new() { ModuleId = module.Id };

    private static EndProfile Profile(string designation, params double[] offsets) => new()
    {
        Id = Guid.NewGuid(),
        Designation = designation,
        Scale = "H0",
        Tracks = [.. offsets.Select(o => new EndProfileTrack { Offset = o, Gauges = [16.5] })],
    };

    /// <summary>
    /// A straight module with end plates at both ends, each with a single track end profile unless said not to, and straight
    /// tracks at <paramref name="tracks"/> mm from its centre line (to the left of +X).
    /// </summary>
    private static PlacedModule Straight(LayoutDrawing plan, string name, double[] tracks, bool withoutLeftProfile = false, bool withoutRightProfile = false) =>
        plan.Layout.Place(new Module { Id = Guid.NewGuid(), Name = name, Drawing = Drawing(tracks, withoutLeftProfile ? null : SingleTrack, withoutRightProfile ? null : SingleTrack) });

    /// <summary>
    /// A straight module whose left end has an end profile and whose right end is an internal plate, or the other way round,
    /// with one track that crosses the internal plate at the given angle off square, through its centre.
    /// </summary>
    private static PlacedModule Oblique(LayoutDrawing plan, string name, double? angleAtRight = null, double? angleAtLeft = null)
    {
        var drawing = Drawing([], angleAtLeft is null ? SingleTrack : null, angleAtRight is null ? SingleTrack : null);
        var track = angleAtRight is { } right
            ? new StraightTrack { Start = new Pose(new Point(ModuleLength, 0), new Angle(180 + right)), Length = 200 }
            : new StraightTrack { Start = new Pose(Point.Origin, new Angle(angleAtLeft!.Value)), Length = 200 };
        drawing.TrackElements.Add(track);
        foreach (var plate in drawing.EndPlates.Where(p => drawing.Exits.Any(e => e.PlateId == p.Id && e.EndProfile is null))) plate.IsInternal = true;
        return plan.Layout.Place(new Module { Id = Guid.NewGuid(), Name = name, Drawing = drawing });
    }

    private static ModuleDrawing Drawing(double[] tracks, EndProfile? leftProfile, EndProfile? rightProfile)
    {
        var left = new ModuleEndPlate { Id = 1, Pose = new Pose(Point.Origin, Angle.Half), Width = PlateWidth };
        var right = new ModuleEndPlate { Id = 2, Pose = new Pose(new Point(ModuleLength, 0), Angle.Zero), Width = PlateWidth };
        return new ModuleDrawing
        {
            MainPath = PathDrawing.From(new PathBuilder(Pose.Origin).Straight(ModuleLength).Build()),
            EndPlates = [left, right],
            Exits =
            [
                new() { Label = "L", Direction = ExitSide.Left, EndProfile = Reference(leftProfile), PlateId = 1, Pose = left.ExitPose(0) },
                new() { Label = "R", Direction = ExitSide.Right, EndProfile = Reference(rightProfile), PlateId = 2, Pose = right.ExitPose(0) },
            ],
            TrackElements = [.. tracks.Select(y => (TrackElement)new StraightTrack { Start = new Pose(new Point(0, y), Angle.Zero), Length = ModuleLength })],
        };

        static CatalogueReference? Reference(EndProfile? profile) => profile is null ? null : new(profile.Id, profile.Designation);
    }
}
