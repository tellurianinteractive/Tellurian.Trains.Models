using Tellurian.Trains.Models.Timetables.Json;

namespace Tellurian.Trains.Models.Timetables.Tests;

[TestClass]
public class TrainCategoriesServiceTests
{
    [TestMethod]
    public async Task ReadsCsvFile()
    {
        var target = new TrainCategoriesFromCsvService();
        var actual = await target.GetAllTrainCategoriesAsync();
        Assert.IsNotNull(actual);
        Assert.HasCount(16, actual);
    }
}
