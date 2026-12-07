using Tellurian.Trains.Models.Drawings.Json;

namespace Tellurian.Trains.Models.Drawings.Tests;

/// <summary>A turntable in a module's track plan: a circle that tracks end on.</summary>
[TestClass]
public sealed class TurntableTests
{
    private const double Diameter = 260;
    private static readonly Point Center = new(-600, 0);

    private static Module WithTurntable()
    {
        var module = TestModules.SampleStraight();
        var radial = new PathBuilder(new Pose(Center + new Vector(0, Diameter / 2), Angle.Quarter)).Straight(200).Build();
        return module.With(m => m.Drawing = m.Drawing.With(d => d.TrackElements =
            [.. d.TrackElements, new Turntable { Center = Center, Diameter = Diameter }, new FlexTrack { Path = PathDrawing.From(radial) }]));
    }

    [TestMethod]
    public void ATurntableIsWrittenAndReadAsATurntable()
    {
        var json = DrawingFileSerializer.Serialize(ModuleFileContent.Create(WithTurntable(), SampleCatalogue.Instance.FindEndProfile));

        var result = new ModuleImporter().Import(json);

        Assert.IsTrue(result.IsSuccess, string.Join(", ", result.Messages.Select(m => m.Text)));
        var turntable = result.Item.Module.Drawing.TrackElements.OfType<Turntable>().Single();
        Assert.AreEqual(Center, turntable.Center);
        Assert.AreEqual(Diameter, turntable.Diameter, Precision);
        Assert.Contains("\"type\": \"turntable\"", json);
    }

    [TestMethod]
    public void ATrackEndingOnTheRimIsNotFree()
    {
        var drawing = WithTurntable().Drawing;

        var free = ModuleGeometry.FreeTrackEnds(drawing, SampleCatalogue.Instance.FindEndProfile);

        Assert.HasCount(1, free, "Only the radial track's outer end is free; its end on the rim isn't.");
        Assert.IsTrue(free[0].IsCloseTo(Center + new Vector(0, (Diameter / 2) + 200)));
    }

    [TestMethod]
    public void ATrackMeetsTheRimAtRightAnglesOrAtTheNearestTrackAngle()
    {
        var anywhere = new Turntable { Center = Center, Diameter = Diameter };
        var fixedAngles = new Turntable { Center = Center, Diameter = Diameter, TrackAngles = [0, 90, 350] };
        var from = Center + Vector.FromAngle(new Angle(80), 400);

        Assert.IsTrue(anywhere.TrackEnd(from).IsCloseTo(Center + Vector.FromAngle(new Angle(80), Diameter / 2)), "Towards the centre.");
        Assert.IsTrue(fixedAngles.TrackEnd(from).IsCloseTo(Center + Vector.FromAngle(new Angle(90), Diameter / 2)), "At 90°, the nearest.");
        Assert.IsTrue(fixedAngles.TrackEnd(Center + Vector.FromAngle(new Angle(5), 400)).IsCloseTo(fixedAngles.RimPoint(0)), "Nearest round the circle.");
        Assert.IsTrue(fixedAngles.TrackEnd(Center + Vector.FromAngle(new Angle(-4), 400)).IsCloseTo(fixedAngles.RimPoint(0)), "0° is nearer than 350° to -4°.");
        Assert.IsTrue(fixedAngles.TrackEnd(Center + Vector.FromAngle(new Angle(-6), 400)).IsCloseTo(fixedAngles.RimPoint(350)), "350° is nearer than 0° to -6°.");
    }

    [TestMethod]
    public void TrackAnglesAreWrittenAndReadOnlyWhenThereAreAny()
    {
        var withAngles = WithTurntable().With(m => m.Drawing = m.Drawing.With(d => d.TrackElements = [.. d.TrackElements.Select(e => e is Turntable t ? t.With(c => ((Turntable)c).TrackAngles = [0, 15, 30]) : e)]));
        var json = DrawingFileSerializer.Serialize(ModuleFileContent.Create(withAngles, SampleCatalogue.Instance.FindEndProfile));
        var without = DrawingFileSerializer.Serialize(ModuleFileContent.Create(WithTurntable(), SampleCatalogue.Instance.FindEndProfile));

        var read = new ModuleImporter().Import(json).Item.Module.Drawing.TrackElements.OfType<Turntable>().Single();

        CollectionAssert.AreEqual(new List<double> { 0, 15, 30 }, read.TrackAngles);
        Assert.DoesNotContain("trackAngles", without, "Tracks may meet it anywhere.");
    }

    [TestMethod]
    public void ATurntableHasNoRoutesAndNeedsNoStationTrack()
    {
        var turntable = new Turntable { Center = Center, Diameter = Diameter };

        Assert.IsEmpty(turntable.Routes());
        Assert.AreEqual(0, turntable.TrackLength, Precision);
        Assert.IsTrue(turntable.IsOnRim(Center + new Vector(Diameter / 2, 0), Tolerance.Length));
        Assert.IsFalse(turntable.IsOnRim(Center, Tolerance.Length));
    }
}
