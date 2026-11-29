
namespace Tellurian.Trains.Models.Timetables.Json;

/// <summary>
/// Service for retrieving train category data from a CSV file.
/// </summary>
/// <param name="path">Optional path to the CSV file containing train category data. If not specified, the train categories embedded in this assembly are read.</param>
public sealed class TrainCategoriesFromCsvService(string? path = null) : ITrainCategoriesService
{
    private const string EmbeddedResourceName = "Tellurian.Trains.Models.Timetables.TrainCategories.csv";

    /// <summary>
    /// Retrieves all train categories from the configured CSV file asynchronously.
    /// </summary>
    /// <param name="cancellationToken">Cancels the reading.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the train categories.</returns>
    public async Task<IReadOnlyList<TrainCategory>> GetAllTrainCategoriesAsync(CancellationToken cancellationToken = default)
    {
        var categories = new List<TrainCategory>(50);
        bool isHeaderLine = true;
        using var reader = path is null ? new StreamReader(SeedData.Open(EmbeddedResourceName)) : new StreamReader(path);
        while (await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false) is { } line)
        {
            if (isHeaderLine) { isHeaderLine = false; continue; }
            categories.Add(FromCsvLine(line));
        }
        return categories;
    }

    private static TrainCategory FromCsvLine(string line)
    {
        var fields = line.Split(',');
        var name = fields[0];
        var prefix = fields[1];
        var suffix = fields[2];
        bool isPassenger = bool.Parse(fields[3]);
        bool isFreight = bool.Parse(fields[4]);
        bool isShunting = bool.Parse(fields[5]);
        string color = fields[6];
        return new TrainCategory()
        {
            Id = NextId,
            Name = name,
            Prefix = prefix,
            Suffix = suffix,
            Content = TrainContent.From(isPassenger, isFreight),
            IsShunting = isShunting,
            Color = color
        };
    }
    static int _nextId = -1000;
    private static int NextId => Interlocked.Decrement(ref _nextId);
}
