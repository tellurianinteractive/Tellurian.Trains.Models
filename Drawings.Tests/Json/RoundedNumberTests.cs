using System.Text.Json;

namespace Tellurian.Trains.Models.Drawings.Json.Tests;

[TestClass]
public sealed class RoundedNumberTests
{
    [TestMethod]
    [DataRow(250.00000000000006, 250.0)]
    [DataRow(499.99999999999994, 500.0)]
    [DataRow(3719.695686662355, 3719.6957)]
    [DataRow(-0.00000000001, 0.0)]
    [DataRow(32.09431228447545, 32.0943)]
    [DataRow(1.5, 1.5)]
    public void ANumberIsRoundedToTenThousandths(double value, double expected) =>
        Assert.AreEqual(expected, RoundedNumberJsonConverter.Round(value));

    [TestMethod]
    public void NegativeZeroIsWrittenAsZero() =>
        Assert.AreEqual("0", JsonSerializer.Serialize(-1e-9, DrawingJsonContext.Default.Options));

    [TestMethod]
    public void TheNumbersOfAFileAreWrittenRounded()
    {
        var standard = new ModuleStandard { ShortName = "H0", RailTopHeight = 1300.0000000000002, DefaultCurveRadius = 1999.9999999999998 };

        var json = JsonSerializer.Serialize(standard, DrawingJsonContext.Default.SharedModuleStandard);

        StringAssert.Contains(json, "\"railTopHeight\": 1300,");
        StringAssert.Contains(json, "\"defaultCurveRadius\": 2000");
    }

    [TestMethod]
    public void PointsPosesAndAnglesAreWrittenRounded()
    {
        JsonSerializerOptions options = new() { Converters = { new PointJsonConverter(), new PoseJsonConverter(), new AngleJsonConverter() } };

        Assert.AreEqual("""{"x":250,"y":-0.0001}""", Compact(JsonSerializer.Serialize(new Point(250.00000000000006, -0.00009999999), options)));
        Assert.AreEqual("""{"x":1.2246,"y":0,"heading":90}""", Compact(JsonSerializer.Serialize(new Pose(new(1.2246467991473532, -1e-12), new(89.99999999999999)), options)));
        Assert.AreEqual("32.0943", JsonSerializer.Serialize(new Angle(32.09431228447545), options));
    }

    private static string Compact(string json) => JsonSerializer.Serialize(JsonDocument.Parse(json).RootElement);
}
