namespace Tellurian.Trains.Models.Diagrams.Tests;

[TestClass]
public class DiagramTextTests
{
    // 4 characters of size 10 are estimated to 24.8 wide, 8 above the baseline and 2 below it.
    [TestMethod]
    [DataRow(DiagramTextAnchor.Start, 0.0, 100.0, 92.0, 24.8, 10.0)]
    [DataRow(DiagramTextAnchor.Middle, 0.0, 87.6, 92.0, 24.8, 10.0)]
    [DataRow(DiagramTextAnchor.End, 0.0, 75.2, 92.0, 24.8, 10.0)]
    [DataRow(DiagramTextAnchor.Start, 90.0, 98.0, 100.0, 10.0, 24.8)]
    [DataRow(DiagramTextAnchor.Start, -90.0, 92.0, 75.2, 10.0, 24.8)]
    public void BoundsFollowAnchorAndAngle(DiagramTextAnchor anchor, double angle, double x, double y, double width, double height)
    {
        var bounds = new DiagramText(100, 100, "1234", anchor, 10, "black") { Angle = angle }.Bounds;

        Assert.AreEqual(x, bounds.X, 0.001);
        Assert.AreEqual(y, bounds.Y, 0.001);
        Assert.AreEqual(width, bounds.Width, 0.001);
        Assert.AreEqual(height, bounds.Height, 0.001);
    }
}
