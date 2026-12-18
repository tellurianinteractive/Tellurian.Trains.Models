namespace Tellurian.Trains.Models.Drawings.Tests.Components;

/// <summary>The text of an area written as large as fits inside it.</summary>
[TestClass]
public sealed class AreaLabelTests
{
    private const double Precision = 1e-6;

    [TestMethod]
    public void AShortTextIsAsHighAsHalfTheArea()
    {
        var label = AreaLabel.Fit(PathDrawing.Rectangle(new Point(5000, 3000), 6000, 2000, Angle.Zero), "Bar");

        Assert.AreEqual(new Point(5000, 3000), label.Center);
        Assert.AreEqual(1000, label.Size, Precision);
        Assert.AreEqual(0, label.Rotation.Degrees, Precision);
    }

    [TestMethod]
    public void ALongTextFitsTheLengthOfTheArea()
    {
        const string text = "Reserved for the N scale layout";
        var label = AreaLabel.Fit(PathDrawing.Rectangle(new Point(0, 0), 6000, 2000, Angle.Zero), text);

        Assert.AreEqual(6000 * AreaLabel.LengthShare / (text.Length * AreaLabel.CharacterWidth), label.Size, Precision);
        Assert.IsLessThan(6000, text.Length * AreaLabel.CharacterWidth * label.Size);
    }

    [TestMethod]
    public void TheTextRunsAlongTheLongerSide()
    {
        var label = AreaLabel.Fit(PathDrawing.Rectangle(new Point(0, 0), 1000, 4000, Angle.Zero), "Stage");

        Assert.AreEqual(90, label.Rotation.Degrees, Precision);
    }

    [TestMethod]
    public void TheTextInASmallAreaIsSmallerThanTheOtherTexts()
    {
        var label = AreaLabel.Fit(PathDrawing.Rectangle(new Point(0, 0), 300, 200, Angle.Zero), "Fire hose cabinet");

        Assert.IsLessThan(300, Box(label, "Fire hose cabinet").Length, "never beyond the area");
    }

    [TestMethod]
    [DataRow("Reserved for the N scale layout")]
    [DataRow("Bar")]
    public void TheTextInAnLIsInsideIt(string text)
    {
        // An L: a long arm along X and a shorter one up the left side; the middle of its bounding box is outside it.
        var area = PathDrawing.Polyline([new(0, 0), new(8000, 0), new(8000, 2000), new(2000, 2000), new(2000, 6000), new(0, 6000)], isClosed: true);

        var label = AreaLabel.Fit(area, text);

        var outline = area.Tessellate();
        Assert.IsGreaterThan(0, label.Size);
        foreach (var corner in Box(label, text).Corners) Assert.IsTrue(outline.Contains(corner), $"{corner} of the text is outside the L");
        Assert.IsGreaterThan(Math.Min(2000 * AreaLabel.HeightShare, 6000 * AreaLabel.LengthShare / (text.Length * AreaLabel.CharacterWidth)) * 0.9, label.Size, "nearly as large as in the long arm alone");
    }

    [TestMethod]
    public void TheSizeOfTheAreaIsUnderTheTextAndBothAreInsideIt()
    {
        var area = PathDrawing.Polyline([new(0, 0), new(8000, 0), new(8000, 2000), new(2000, 2000), new(2000, 6000), new(0, 6000)], isClosed: true);
        const string text = "Reserved for the N scale layout";
        var squareMetres = AreaDimensions.SquareMetresText(area);

        var label = AreaLabel.Fit(area, text, squareMetres);

        Assert.AreEqual(24, AreaDimensions.SquareMetres(area), Precision, "8 × 2 m and 2 × 4 m");
        Assert.AreEqual("24 m²", squareMetres);
        Assert.IsTrue(label.HasSubtitle);
        var outline = area.Tessellate();
        foreach (var corner in Box(label, text).Corners.Concat(Box(label with { Center = label.Subtitle, Size = label.SubtitleSize, HasSubtitle = false }, squareMetres).Corners))
            Assert.IsTrue(outline.Contains(corner), $"{corner} is outside the L");
        Assert.IsGreaterThan(0, (label.Title - label.Subtitle).Dot(Vector.FromAngle(label.Rotation + Angle.Quarter)), "the size under the text");
    }

    /// <summary>The box the text takes, and its length.</summary>
    private static (double Length, Point[] Corners) Box(AreaLabel label, string text)
    {
        var length = text.Length * AreaLabel.CharacterWidth * label.Size;
        var (along, across) = (Vector.FromAngle(label.Rotation) * (length / 2), Vector.FromAngle(label.Rotation + Angle.Quarter) * (label.Size / 2));
        return (length, [label.Title - along - across, label.Title + along - across, label.Title + along + across, label.Title - along + across]);
    }
}
