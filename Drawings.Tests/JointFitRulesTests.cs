using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Models.Drawings.Tests;

/// <summary>
/// How two ends with end profiles fit (decided 2026-12-14), with end profiles like the MMM ones: 1F280, 1F480 and 1F680 all have their
/// track 140 mm from one side, so they fit each other though it isn't in the middle of the wider ones.
/// </summary>
[TestClass]
public sealed class JointFitRulesTests
{
    private const ProfileOrientation Normal = ProfileOrientation.Normal;
    private const ProfileOrientation Mirrored = ProfileOrientation.Mirrored;
    private const double FromSide = 140;

    private static readonly double[] MmmHoles = [-100, -57, 57, 100];

    private static JointFit Fit(EndProfile a, EndProfile b, ProfileOrientation oa = Normal, ProfileOrientation ob = Mirrored) =>
        JointFitEvaluator.Evaluate(a, oa, b, ob).Fit;

    [TestMethod]
    [DataRow(280, 480)]
    [DataRow(280, 680)]
    [DataRow(480, 680)]
    [DataRow(480, 480)]
    public void AnyTwoWidthsFitWhenTheTrackIsAsFarFromOneSide(double first, double second)
    {
        Assert.AreEqual(JointFit.Fits, Fit(Mmm(first), Mmm(second)));
        Assert.AreEqual(JointFit.Fits, Fit(Mmm(second), Mmm(first)));
        Assert.AreEqual(JointFit.Fits, Fit(Mmm(first), Mmm(second), Mirrored, Normal));
    }

    [TestMethod]
    public void AWiderEndFitsANarrowerOneEitherWay() =>
        Assert.AreEqual(JointFit.Fits, Fit(Mmm(480), Mmm(280), Normal, Normal));

    // They overlap by 280 mm and can be bolted, but each sticks out 200 mm on its own side: it works, but isn't perfect.
    [TestMethod]
    public void EqualAsymmetricEndsTurnedAgainstEachOtherDoNotMatch()
    {
        var result = JointFitEvaluator.Evaluate(Mmm(480), Normal, Mmm(480), Normal);

        Assert.AreEqual(JointFit.FitsWithMismatch, result.Fit);
        Assert.AreEqual(JoinMethod.Bolted, result.JoinMethod);
        Assert.AreEqual(0, result.GroundLineDeviation!.Value.Maximum, 1e-6, "The landscape is the same where both are.");
    }

    [TestMethod]
    public void DoubleTrackMustHaveTheSameDistanceCentreToCentreWhereverItIs()
    {
        Assert.AreEqual(JointFit.Fits, Fit(Mmm(337, 57), Mmm(480, 57)));
        Assert.AreEqual(JointFit.Incompatible, Fit(Mmm(337, 57), Mmm(480, 46)));
    }

    [TestMethod]
    public void SingleTrackCanAlwaysBeJoinedAtWorstWithClamps()
    {
        var otherHoles = Mmm(500).With(p => { p.ScrewHoles = [new(new(0, -90), 12), new(new(40, -90), 12)]; });

        Assert.AreEqual(JointFit.FitsWithClamps, Fit(Mmm(280), otherHoles));
    }

    [TestMethod]
    public void OneHoleIsNotEnoughToBoltTheEnds()
    {
        var one = Mmm(280).With(p => { p.ScrewHoles = [p.ScrewHoles[0]]; });

        Assert.AreEqual(JointFit.FitsWithClamps, Fit(one, one, Normal, Mirrored));
    }

    [TestMethod]
    public void WhatIsMissingIsNotFulfilled()
    {
        var noHoles = Mmm(280).With(p => { p.ScrewHoles = []; });
        var noLandscape = Mmm(280).With(p => { p.GroundLine = null; });

        Assert.AreEqual(JointFit.FitsWithClamps, Fit(noHoles, Mmm(280)));
        Assert.AreEqual(JointFit.FitsWithMismatch, Fit(noLandscape, Mmm(280)));
    }

    /// <summary>An end profile <paramref name="width"/> mm wide with its first track 140 mm from the left side, flat landscape and the same holes beside the tracks.</summary>
    private static EndProfile Mmm(double width, double? centreDistance = null)
    {
        var left = -width / 2;
        double[] tracks = centreDistance is { } cc ? [left + FromSide, left + FromSide + cc] : [left + FromSide];
        var middle = tracks.Average();
        return new()
        {
            Id = Guid.NewGuid(),
            Designation = $"{tracks.Length}F{width}",
            Scale = "H0",
            Outline = PathDrawing.Polyline([new(left, -4), new(-left, -4), new(-left, -110), new(left, -110)], isClosed: true),
            GroundLine = PathDrawing.Polyline([new(left, -4), new(-left, -4)]),
            Tracks = [.. tracks.Select(t => new EndProfileTrack { Offset = t, Gauges = [16.5] })],
            ScrewHoles = [.. MmmHoles.Select(h => new ScrewHole(new(middle + h, -56), 12))],
        };
    }
}
