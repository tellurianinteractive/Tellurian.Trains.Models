namespace Tellurian.Trains.Models.Timetables.Tests;

/// <summary>Giving a train another category keeps the category and its id in step (<c>SetCategory</c>).</summary>
[TestClass]
public sealed class TrainCategoryChangeTests
{
    private static readonly TrainCategory Passenger = new() { Id = 1, Name = "Passenger", Prefix = "P" };
    private static readonly TrainCategory Freight = new() { Id = 2, Name = "Freight", Prefix = "G" };

    [TestMethod]
    public void ACategoryIsGivenWithItsId()
    {
        var train = new Train(1, Passenger, 101);

        train.SetCategory(Freight);

        Assert.AreSame(Freight, train.Category);
        Assert.AreEqual(2, train.CategoryId);
    }

    [TestMethod]
    public void NoCategoryClearsTheId()
    {
        var train = new Train(1, Passenger, 101);

        train.SetCategory(null);

        Assert.IsNull(train.Category);
        Assert.IsNull(train.CategoryId);
    }
}
