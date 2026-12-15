using System.Text.Json;

namespace Tellurian.Trains.Models.Drawings.Tests;

/// <summary>
/// End plates drawn as parts of a module drawing (ModuleDrawing §4.2): drawn before they have end profiles, and an end
/// profile placed on one at an offset, with what is beyond the plate left out of the drawing and of the fit check.
/// </summary>
[TestClass]
public sealed class EndPlateTests
{
    // A plate at the origin heading out along −X, as the first plate of a module: its left corner (seen from outside)
    // is at +Y, its right corner at −Y.
    private static ModuleEndPlate Plate(int id = 1, double width = 600) => new() { Id = id, Pose = new(Point.Origin, Angle.Half), Width = width };

    private static ModuleExit ExitOn(ModuleEndPlate plate, EndProfile profile, double offset, ProfileOrientation orientation = ProfileOrientation.Normal) => new()
    {
        Label = "A",
        Direction = ExitSide.Left,
        EndProfile = new(profile.Id, profile.Designation),
        Orientation = orientation,
        PlateId = plate.Id,
        PlateOffset = offset,
        Pose = plate.ExitPose(offset),
    };

    [TestMethod]
    public void CornersAreSeenFromOutside()
    {
        var plate = Plate();
        Assert.AreEqual(300, plate.LeftCorner.Y, Precision);
        Assert.AreEqual(-300, plate.RightCorner.Y, Precision);
    }

    // The offset is in end view X, so positive is towards the right corner.
    [TestMethod]
    public void ExitIsAtItsOffsetAlongThePlate()
    {
        var pose = Plate().ExitPose(100);
        Assert.AreEqual(-100, pose.Position.Y, Precision);
        Assert.AreEqual(Angle.Half, pose.Heading);
    }

    [TestMethod]
    public void SpanIsThePartOfTheProfileOnThePlate()
    {
        var plate = Plate();
        var exit = ExitOn(plate, TestProfiles.FremoSingle(), 100);
        var drawing = new ModuleDrawing { EndPlates = [plate], Exits = [exit] };

        var span = ModuleGeometry.PlateSpan(drawing, exit)!.Value;
        Assert.AreEqual(-400, span.From, Precision);
        Assert.AreEqual(200, span.To, Precision);
    }

    [TestMethod]
    public void ExitWithAPlateOfItsOwnHasNoSpan()
    {
        var exit = new ModuleExit { Label = "A", EndProfile = new(Guid.NewGuid(), "P"), Pose = new(Point.Origin, Angle.Half) };
        Assert.IsNull(ModuleGeometry.PlateSpan(new ModuleDrawing { Exits = [exit] }, exit));
    }

    [TestMethod]
    public void SpansIntersectAndMirror()
    {
        var a = new PlateSpan(-400, 200);
        Assert.AreEqual(new PlateSpan(-200, 400), a.MirroredX());
        Assert.AreEqual(new PlateSpan(-250, 200), a.Intersect(new PlateSpan(-250, 250)));
        Assert.IsTrue(a.Intersect(new PlateSpan(300, 500)).IsEmpty);
        Assert.IsNull(PlateSpan.Intersect(null, null));
        Assert.AreEqual(a, PlateSpan.Intersect(null, a));
    }

    [TestMethod]
    public void ProfileOnItsPlateIsKeptAsItIs()
    {
        var profile = TestProfiles.FremoSingle();
        Assert.AreSame(profile, profile.ClippedTo(new PlateSpan(-250, 250)));
        Assert.AreSame(profile, profile.ClippedTo((PlateSpan?)null));
    }

    // The FREMO test profile is 500 mm wide with screw holes at ±150: on a plate from −100 to 300, its left part is gone.
    [TestMethod]
    public void ProfileIsCutAtTheEndsOfThePlate()
    {
        var clipped = TestProfiles.FremoSingle().ClippedTo(new PlateSpan(-100, 300));

        var outline = clipped.Outline!.ToPath().Bounds;
        Assert.AreEqual(-100, outline.Min.X, Precision);
        Assert.AreEqual(250, outline.Max.X, Precision);
        Assert.IsTrue(clipped.ScrewHoles.All(h => h.Center.X > 0));
        Assert.HasCount(2, clipped.ScrewHoles);
        Assert.HasCount(1, clipped.Tracks);
        Assert.IsNull(clipped.Plate);
    }

    [TestMethod]
    public void GroundLineIsCutAtTheEndsOfThePlate()
    {
        var profile = TestProfiles.FremoSingle().With(edited => { edited.GroundLine = PathDrawing.Polyline([new(-250, 10), new(0, -40), new(250, -40)]); });
        var line = profile.ClippedTo(new PlateSpan(-125, 100)).GroundLine!.Tessellate().Points;
        Assert.AreEqual(-125, line[0].X, Precision);
        Assert.AreEqual(-15, line[0].Y, Precision);
        Assert.AreEqual(100, line[^1].X, Precision);
    }

    [TestMethod]
    public void ShadingIsOnlyWhereTheProfileIsOnThePlate()
    {
        var plate = Plate(width: 200);
        var exit = ExitOn(plate, TestProfiles.FremoSingle(), 0);
        var drawing = new ModuleDrawing { EndPlates = [plate], Exits = [exit] };

        var shade = ProfileShading.Shades(exit, TestProfiles.FremoSingle(), ModuleGeometry.PlateSpan(drawing, exit)).Single();
        Assert.AreEqual(200, shade.Corners[^1].DistanceTo(shade.Corners[^2]), Precision);
    }

    // Two profiles side by side on a plate too narrow for both, as in a drawing that crashed the module view: the second
    // starts at the plate's corner, so nothing of it with a width is on the plate.
    [TestMethod]
    public void AProfileThatOnlyTouchesItsPlateHasNothingOnIt()
    {
        var plate = Plate(width: 200);
        var exit = ExitOn(plate, TestProfiles.FremoSingle(), 350);
        var drawing = new ModuleDrawing { EndPlates = [plate], Exits = [exit] };
        var span = ModuleGeometry.PlateSpan(drawing, exit);

        var clipped = TestProfiles.FremoSingle().ClippedTo(span);
        Assert.IsNull(clipped.Outline);
        Assert.IsNull(clipped.GroundLine);
        Assert.IsEmpty(ProfileShading.Shades(exit, TestProfiles.FremoSingle(), span));
    }

    [TestMethod]
    public void CuttingAtACornerGivesNoRepeatedPoints()
    {
        var profile = TestProfiles.FremoSingle().With(edited => { edited.GroundLine = PathDrawing.Polyline([new(-250, 10), new(0, -40), new(250, -40)]); });
        var clipped = profile.ClippedTo(new PlateSpan(0, 300));

        foreach (var points in new[] { clipped.Outline!.Tessellate().Points, clipped.GroundLine!.Tessellate().Points })
            for (var i = 1; i < points.Count; i++) Assert.IsFalse(points[i].IsCloseTo(points[i - 1]), $"Point {i} repeats the one before.");
    }

    // A wider profile than its plate: what is beyond the plate isn't compared, so a 700 mm profile on a 500 mm plate
    // meets a 500 mm profile without a difference in the outline.
    [TestMethod]
    public void FitIgnoresWhatIsBeyondThePlates()
    {
        var narrow = TestProfiles.FremoSingle();
        var wide = EndProfileTemplate.Create(new() { Designation = "WIDE", Scale = "H0", PlateWidth = 700, PlateTop = -40, PlateBottom = -140, Gauge = TestProfiles.H0Gauge, ScrewHoles = [new(-150, -70), new(150, -70), new(-150, -110), new(150, -110)], ScrewHolePattern = "FREMO-H0" });

        var unplaced = JointFitEvaluator.Evaluate(narrow, ProfileOrientation.Normal, wide, ProfileOrientation.Normal);
        var onPlates = JointFitEvaluator.Evaluate(narrow, ProfileOrientation.Normal, null, wide, ProfileOrientation.Normal, new PlateSpan(-250, 250));

        Assert.IsTrue(unplaced.Differences.HasFlag(FitDifferences.Outline));
        Assert.IsFalse(onPlates.Differences.HasFlag(FitDifferences.Outline));
        Assert.AreEqual(JointFit.Fits, onPlates.Fit);
    }

    // Plates of different widths: only the stretch where both are is compared.
    [TestMethod]
    public void FitComparesWhereBothPlatesAre()
    {
        var narrow = TestProfiles.FremoSingle();
        var wide = EndProfileTemplate.Create(new() { Designation = "WIDE", Scale = "H0", PlateWidth = 700, PlateTop = -40, PlateBottom = -140, Gauge = TestProfiles.H0Gauge, ScrewHoles = [new(-150, -70), new(150, -70), new(-150, -110), new(150, -110)], ScrewHolePattern = "FREMO-H0" });

        var result = JointFitEvaluator.Evaluate(narrow, ProfileOrientation.Normal, new PlateSpan(-250, 150), wide, ProfileOrientation.Normal, null);

        Assert.IsFalse(result.Differences.HasFlag(FitDifferences.Outline));
    }

    [TestMethod]
    public void OutlineCanBeMadeOfPlatesWithoutEndProfiles()
    {
        var first = Plate(1, 500);
        var second = new ModuleEndPlate { Id = 2, Pose = new(new Point(1000, 0), Angle.Zero), Width = 500 };
        var drawing = new ModuleDrawing
        {
            EndPlates = [first, second],
            Sides =
            [
                new() { FromPlate = 1, ToPlate = 2, Path = PathDrawing.Polyline([first.RightCorner, second.LeftCorner]) },
                new() { FromPlate = 2, ToPlate = 1, Path = PathDrawing.Polyline([second.RightCorner, first.LeftCorner]) },
            ],
        };

        var outline = ModuleGeometry.Outline(drawing, _ => null)!;
        Assert.AreEqual(500_000, Math.Abs(outline.Tessellate().SignedArea), Precision);
        Assert.HasCount(2, ModuleGeometry.Plates(drawing, _ => null));
        Assert.AreEqual(ModuleKind.Invalid, drawing.Kind);
    }

    [TestMethod]
    public void PlatesHaveTheirExits()
    {
        var plate = Plate();
        var exit = ExitOn(plate, TestProfiles.FremoSingle(), 50);
        var drawing = new ModuleDrawing { EndPlates = [plate, Plate(2)], Exits = [exit] };

        var plates = ModuleGeometry.Plates(drawing, _ => null);
        Assert.AreSame(exit, plates[0].Exit);
        Assert.IsEmpty(plates[1].Exits);
        Assert.AreEqual(3, drawing.FreeEndPlateId());
    }

    [TestMethod]
    public void ExitsFollowTheirPlates()
    {
        var plate = Plate();
        var exit = ExitOn(plate, TestProfiles.FremoSingle(), 50);
        var drawing = new ModuleDrawing { EndPlates = [plate], Exits = [exit] };

        plate.Pose = new(new Point(10, 0), Angle.Half);
        exit.PlateOffset = -20;
        drawing.PlaceExitsOnPlates();

        Assert.AreEqual(10, exit.Pose.Position.X, Precision);
        Assert.AreEqual(20, exit.Pose.Position.Y, Precision);
    }

    // A track from the plate into the module: only its end at the plate is marked, heading out of the module, and only when marked.
    [TestMethod]
    public void TheEndOfATrackThatIsNotJoinedIsMarkedAtItsPlate()
    {
        var plate = Plate();
        var track = new StraightTrack { Id = 1, Start = new(new Point(0, 100), Angle.Zero), Length = 1000 };
        var drawing = new ModuleDrawing { EndPlates = [plate], TrackElements = [track] };
        var plates = ModuleGeometry.AvailablePlates(drawing, null);
        Assert.IsEmpty(ModuleGeometry.EndsNotJoined(drawing, plates));

        track.IsFutureExtension = true;

        var end = ModuleGeometry.EndsNotJoined(drawing, plates).Single();
        Assert.AreEqual(0, end.Position.X, Precision);
        Assert.AreEqual(100, end.Position.Y, Precision);
        Assert.AreEqual(Angle.Half, end.Heading);
    }

    [TestMethod]
    public void TrackBeyondThePlateIsFound()
    {
        var plate = Plate(width: 200);
        var exit = ExitOn(plate, TestProfiles.FremoSingle(), 90);
        var drawing = new ModuleDrawing { EndPlates = [plate], Exits = [exit] };

        Assert.HasCount(1, ModuleGeometry.TracksBeyondPlate(drawing, exit, TestProfiles.FremoSingle()));
        exit.PlateOffset = 0;
        drawing.PlaceExitsOnPlates();
        Assert.IsEmpty(ModuleGeometry.TracksBeyondPlate(drawing, exit, TestProfiles.FremoSingle()));
    }

    [TestMethod]
    public void PlatesAreWrittenAndRead()
    {
        var plate = Plate();
        var exit = ExitOn(plate, TestProfiles.FremoSingle(), 75.5);
        var drawing = new ModuleDrawing
        {
            EndPlates = [plate, Plate(2, 450)],
            Exits = [exit],
            Sides = [new() { FromPlate = 1, ToPlate = 2, FromExit = ExitPlace.Left, Path = PathDrawing.Polyline([Point.Origin, new(1, 1)]) }],
        };

        var json = JsonSerializer.Serialize(drawing, DrawingJsonContext.Default.ModuleDrawing);
        var read = JsonSerializer.Deserialize(json, DrawingJsonContext.Default.ModuleDrawing)!;

        Assert.HasCount(2, read.EndPlates);
        Assert.AreEqual(450, read.EndPlate(2)!.Width, Precision);
        Assert.AreEqual(1, read.Exits[0].PlateId);
        Assert.AreEqual(75.5, read.Exits[0].PlateOffset, Precision);
        Assert.AreEqual(2, read.Sides[0].ToPlate);
        Assert.IsNull(read.Sides[0].ToExit);
    }

    [TestMethod]
    public void CopyHasItsOwnPlates()
    {
        var drawing = new ModuleDrawing { EndPlates = [Plate()] };
        var copy = drawing.Copy();
        copy.EndPlates[0].Width = 1;
        Assert.AreEqual(600, drawing.EndPlates[0].Width, Precision);
        Assert.IsFalse(drawing.IsEmpty);
    }
}
