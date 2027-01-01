using Tellurian.Trains.Models.Drawings.Geometry;
using Tellurian.Trains.Models.Drawings.Json;

namespace Tellurian.Trains.Models.Drawings.Tests;

/// <summary>Which modules the Module Registry's dimensions describe, and what they are, with and without a drawn main path.</summary>
[TestClass]
public sealed class ModuleRegistryDimensionsTests
{
    private const double Precision = 0.01;
    private const double Width = 500;

    private static ModuleRegistryDimensions Of(ModuleDrawing drawing) => ModuleRegistryDimensions.From(drawing, _ => null);

    /// <summary>A module along <paramref name="main"/> with two end plates, sides beside it and a track 23 mm to the left of it.</summary>
    private static ModuleDrawing Along(SegmentPath main, bool hasMainPath = true, bool hasTrack = true) => new()
    {
        MainPath = hasMainPath ? PathDrawing.From(main) : null,
        EndPlates = [new() { Id = 1, Pose = main.StartPose.Reversed(), Width = Width }, new() { Id = 2, Pose = main.EndPose, Width = Width }],
        Sides =
        [
            new() { FromPlate = 1, ToPlate = 2, Path = PathDrawing.From(main.Offset(-Width / 2)) },
            new() { FromPlate = 2, ToPlate = 1, Path = PathDrawing.From(main.Offset(Width / 2).Reversed()) },
        ],
        TrackElements = hasTrack ? [new FlexTrack { Id = 1, Path = PathDrawing.From(main.Offset(23)) }] : [],
    };

    private static PathBuilder Start => new(new Pose(new Point(100, 200), new Angle(20)));

    private static void AssertDimensions(ModuleRegistryDimensions actual, double straight, double? radius, double? angle)
    {
        Assert.AreEqual(ModuleShape.Regular, actual.Shape);
        Assert.AreEqual(straight, actual.Straight!.Value, Precision);
        Assert.AreEqual(radius ?? 0, actual.Radius ?? 0, Precision);
        Assert.AreEqual(angle ?? 0, actual.Angle ?? 0, Precision);
        Assert.AreEqual(angle is null, actual.Angle is null);
        Assert.AreEqual(straight + (radius ?? 0) * (angle ?? 0) * Math.PI / 180, actual.Length!.Value, Precision);
        Assert.AreEqual(Width, actual.Width!.Value, Precision);
    }

    [TestMethod]
    [DataRow(true, DisplayName = "With a main path")]
    [DataRow(false, DisplayName = "Without a main path")]
    public void AStraightACurveAndBothAreDescribed(bool hasMainPath)
    {
        AssertDimensions(Of(Along(Start.Straight(1050).Build(), hasMainPath)), 1050, null, null);
        AssertDimensions(Of(Along(Start.Curve(2000, 30).Build(), hasMainPath)), 0, 2000, 30);
        AssertDimensions(Of(Along(Start.Curve(2000, -30).Build(), hasMainPath)), 0, 2000, 30);
        AssertDimensions(Of(Along(Start.Straight(300).Curve(2500, 15).Build(), hasMainPath)), 300, 2500, 15);
        AssertDimensions(Of(Along(Start.Curve(2500, -15).Straight(300).Build(), hasMainPath)), 300, 2500, 15);
    }

    [TestMethod]
    public void AStraightAndACurveAreNotGuessedWithoutTracksThatFollowThem()
    {
        var straightAndCurve = Start.Straight(300).Curve(2500, 15).Build();
        var curveBetweenStraights = Start.Straight(600).Curve(1000, 30).Straight(300).Build();

        Assert.AreEqual(ModuleShape.Unknown, Of(Along(straightAndCurve, hasMainPath: false, hasTrack: false)).Shape);
        Assert.AreEqual(ModuleShape.Unknown, Of(Along(curveBetweenStraights, hasMainPath: false)).Shape);
        AssertDimensions(Of(Along(curveBetweenStraights)), 900, 1000, 30);
    }

    [TestMethod]
    public void OtherShapesAreIrregularWithOnlyALength()
    {
        SegmentPath[] shapes =
        [
            Start.Curve(2000, 20).Curve(2000, -20).Build(),
            Start.Curve(2000, 15).Curve(3000, 15).Build(),
        ];
        foreach (var main in shapes)
        {
            var dimensions = Of(Along(main));
            Assert.AreEqual(new ModuleRegistryDimensions { Shape = ModuleShape.Irregular, Length = dimensions.Length }, dimensions);
            Assert.AreEqual(main.Length, dimensions.Length!.Value, Precision);
            Assert.AreEqual(ModuleShape.Unknown, Of(Along(main, hasMainPath: false)).Shape, "Not told by the end plates.");
        }
        var corner = Along(Start.Straight(1000).Build());
        corner.MainPath = PathDrawing.Polyline([new(0, 0), new(500, 0), new(1000, 100)]);
        Assert.AreEqual(ModuleShape.Irregular, Of(corner).Shape, "A main path with a corner.");
    }

    [TestMethod]
    public void MoreThanTwoEndPlatesAreIrregularAlsoWithAMainPath()
    {
        var drawing = Along(Start.Straight(1500).Build());
        drawing.EndPlates.Add(new() { Id = 3, Pose = Pose.Origin, Width = 100 });

        var dimensions = Of(drawing);

        Assert.AreEqual(ModuleShape.Irregular, dimensions.Shape);
        Assert.AreEqual(1500, dimensions.Length!.Value, Precision);
        Assert.IsNull(dimensions.Straight);
        Assert.IsNull(dimensions.Width);
    }

    /// <summary>A junction without a main path: a straight track from plate 1 to 2, and a branch from it to plate 3, farther away.</summary>
    private static ModuleDrawing Junction(bool isBranchJoined = true) => new()
    {
        EndPlates =
        [
            new() { Id = 1, Pose = new(Point.Origin, Angle.Half), Width = 100 },
            new() { Id = 2, Pose = new(new(1000, 0), Angle.Zero), Width = 100 },
            new() { Id = 3, Pose = new(new(1400, 300), Angle.Zero), Width = 100 },
        ],
        TrackElements =
        [
            new FlexTrack { Id = 1, Path = PathDrawing.Polyline([new(0, 0), new(1000, 0)]) },
            new FlexTrack { Id = 2, Path = PathDrawing.Polyline([new(isBranchJoined ? 200 : 300, isBranchJoined ? 0 : 100), new(1000, 300), new(1400, 300)]) },
        ],
    };

    [TestMethod]
    public void AModuleWithMoreThanTwoEndPlatesHasTheLengthOfItsLongestWayAlongTheTracks()
    {
        var dimensions = Of(Junction());

        Assert.AreEqual(ModuleShape.Irregular, dimensions.Shape);
        Assert.AreEqual(200 + Math.Sqrt(800 * 800 + 300 * 300) + 400, dimensions.Length!.Value, Precision);
        Assert.AreEqual(1000, Of(Junction(isBranchJoined: false)).Length!.Value, Precision, "No tracks join the third end plate.");
    }

    [TestMethod]
    public void WithoutTracksBetweenEndPlatesThereIsNoLength()
    {
        var drawing = Junction();
        drawing.TrackElements = [new FlexTrack { Id = 1, Path = PathDrawing.Polyline([new(0, 0), new(600, 0)]) }];
        Assert.IsNull(Of(drawing).Length);

        drawing.EndPlates = [drawing.EndPlates[0]];
        Assert.AreEqual(600, Of(drawing).Length!.Value, Precision, "With one end plate, to the end of the track.");
        drawing.TrackElements = [];
        Assert.IsNull(Of(drawing).Length);
    }

    [TestMethod]
    public void SeveralEndProfilesOnTwoEndPlatesAreDescribed()
    {
        var drawing = Along(Start.Straight(1500).Build());
        drawing.Exits =
        [
            .. new[] { (1, "A"), (1, "B"), (2, "C") }.Select(e => new ModuleExit { Label = e.Item2, PlateId = e.Item1, Pose = drawing.EndPlate(e.Item1)!.Pose }),
        ];

        AssertDimensions(Of(drawing), 1500, null, null);
    }

    [TestMethod]
    public void OneEndPlateNeedsAMainPath()
    {
        var drawing = new ModuleDrawing { EndPlates = [new() { Id = 1, Pose = Pose.Origin, Width = Width }], MainPath = PathDrawing.From(new PathBuilder(Pose.Origin.Reversed()).Straight(1200).Build()) };
        Assert.AreEqual(ModuleShape.Regular, Of(drawing).Shape);
        Assert.AreEqual(1200, Of(drawing).Straight!.Value, Precision);

        drawing.MainPath = null;
        Assert.AreEqual(ModuleShape.Irregular, Of(drawing).Shape);
    }

    [TestMethod]
    public void ASideThatDoesNotMeetItsEndPlateGivesAllButTheWidth()
    {
        var drawing = Along(Start.Straight(1000).Build());
        var start = drawing.Sides[0].Path.Start;
        drawing.Sides[0].Path = PathDrawing.Polyline([start + new Vector(0, 2), drawing.Sides[0].Path.ToPath().End]);
        Assert.ThrowsExactly<InvalidOperationException>(() => ModuleGeometry.Outline(drawing, _ => null));

        var data = ModuleRegistryData.From(new ModuleFileContent { Module = new Module { Name = "Gap", Drawing = drawing } });

        Assert.AreEqual(1000, data.Dimensions!.Straight!.Value, Precision);
        Assert.IsNull(data.Dimensions.Width);
        Assert.AreEqual(1000, data.Measures!.Length!.Value, Precision);
        Assert.IsNull(data.Measures.Width);
    }

    [TestMethod]
    public void OtherPlacesOfTwoEndPlatesShowNoMainPath()
    {
        Pose[] facing = [Pose.Origin.Reversed(), new(new(1000, 0), Angle.Zero)];
        Assert.IsNotNull(ModuleMainPath.Find(facing));
        Assert.IsNull(ModuleMainPath.Find([facing[0]]), "One end plate.");
        Assert.IsNull(ModuleMainPath.Find([.. facing, facing[1]]), "Three end plates.");
        Assert.IsNull(ModuleMainPath.Find([facing[0].Reversed(), facing[1].Reversed()]), "Facing away from each other.");
        Assert.IsNull(ModuleMainPath.Find([facing[0], new(new(1000, 50), Angle.Zero)]), "Offset sideways.");
        Assert.IsNull(ModuleMainPath.Find([facing[0], new(new(0, 1000), Angle.Half)]), "A turn back.");
    }
}
