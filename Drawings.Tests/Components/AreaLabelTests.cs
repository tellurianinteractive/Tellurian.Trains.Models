namespace Tellurian.Trains.Models.Drawings.Tests.Components;

/// <summary>The text of an area written as large as fits inside it.</summary>
[TestClass]
public sealed class AreaLabelTests
{
    private const double Precision = 1e-6;

    [TestMethod]
    public void AShortTextIsAsHighAsHalfTheArea()
    {
        var label = AreaLabel.Fit(PathDrawing.Rectangle(new Point(5000, 3000), 6000, 2000, Angle.Zero), "Bar", 50);

        Assert.AreEqual(new Point(5000, 3000), label.Center);
        Assert.AreEqual(1000, label.Size, Precision);
        Assert.AreEqual(0, label.Rotation.Degrees, Precision);
    }

    [TestMethod]
    public void ALongTextFitsTheLengthOfTheArea()
    {
        const string text = "Reserved for the N scale layout";
        var label = AreaLabel.Fit(PathDrawing.Rectangle(new Point(0, 0), 6000, 2000, Angle.Zero), text, 50);

        Assert.AreEqual(6000 * AreaLabel.LengthShare / (text.Length * AreaLabel.CharacterWidth), label.Size, Precision);
        Assert.IsLessThan(6000, text.Length * AreaLabel.CharacterWidth * label.Size);
    }

    [TestMethod]
    public void TheTextRunsAlongTheLongerSide()
    {
        var label = AreaLabel.Fit(PathDrawing.Rectangle(new Point(0, 0), 1000, 4000, Angle.Zero), "Stage", 50);

        Assert.AreEqual(90, label.Rotation.Degrees, Precision);
    }

    [TestMethod]
    public void TheTextIsNeverSmallerThanTheOtherTexts()
    {
        var label = AreaLabel.Fit(PathDrawing.Rectangle(new Point(0, 0), 300, 200, Angle.Zero), "Fire hose cabinet", 120);

        Assert.AreEqual(120, label.Size, Precision);
    }
}
