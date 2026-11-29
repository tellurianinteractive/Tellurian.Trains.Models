using Tellurian.Trains.Models.Timetables.Json;

namespace Tellurian.Trains.Models.Timetables.Tests;

/// <summary>
/// The default constructors read the seed data embedded in the assembly, so a NuGet consumer gets it without files in
/// the output folder.
/// </summary>
[TestClass]
public class SeedDataTests
{
    [TestMethod]
    public void SeedDataIsEmbeddedInTheAssembly()
    {
        var names = typeof(CompaniesFromJsonService).Assembly.GetManifestResourceNames();
        Assert.Contains("Tellurian.Trains.Models.Timetables.OperatingCompanies.json", names);
        Assert.Contains("Tellurian.Trains.Models.Timetables.TrainCategories.csv", names);
    }

    [TestMethod]
    public void SeedDataIsNotCopiedToTheOutputFolder()
    {
        var output = typeof(CompaniesFromJsonService).Assembly.Location;
        var folder = Path.GetDirectoryName(output)!;
        Assert.IsFalse(File.Exists(Path.Combine(folder, "JSON", "OperatingCompanies.json")));
        Assert.IsFalse(File.Exists(Path.Combine(folder, "CSV", "TrainCategories.csv")));
    }

    [TestMethod]
    public async Task DefaultConstructorReadsEmbeddedCompanies()
    {
        var companies = (await new CompaniesFromJsonService().GetAllCompaniesAsync()).ToList();
        Assert.IsGreaterThan(1000, companies.Count);
        var vr = companies.Single(c => c.Id == 10);
        Assert.AreEqual("VR", vr.Signature);
        Assert.AreEqual(Country.ByCountryCode("FI")?.Id, vr.CountryId);
    }

    [TestMethod]
    public async Task DefaultConstructorReadsEmbeddedTrainCategories()
    {
        var categories = (await new TrainCategoriesFromCsvService().GetAllTrainCategoriesAsync()).ToList();
        Assert.HasCount(16, categories);
        Assert.IsTrue(categories.All(c => !string.IsNullOrWhiteSpace(c.Name)));
    }
}
