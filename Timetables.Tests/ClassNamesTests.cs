using System.Globalization;

namespace Tellurian.Trains.Models.Timetables.Tests;

[TestClass]
public class ClassNamesTests
{
    [TestMethod]
    [DataRow("sv", "Company", "Företag")]
    [DataRow("de", "Company", "Gesellschaft")]
    [DataRow("sv", "Train", "Tåg")]
    public void ClassNameResolvesFromTheClassesResources(string language, string key, string expected)
    {
        CultureInfo.CurrentUICulture = new CultureInfo(language);
        Assert.AreEqual(expected, ClassNames.Localized(key));
    }

    [TestMethod]
    public void UnknownClassNameFallsBackToTheKey()
    {
        CultureInfo.CurrentUICulture = new CultureInfo("sv");
        Assert.AreEqual("NoSuchClass", ClassNames.Localized("NoSuchClass"));
    }
}
