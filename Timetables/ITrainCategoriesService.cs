namespace Tellurian.Trains.Models.Timetables;

/// <summary>
/// Defines a service for retrieving train category information.
/// </summary>
public interface ITrainCategoriesService
{
    /// <summary>
    /// Retrieves all available train categories asynchronously.
    /// </summary>
    /// <param name="cancellationToken">Cancels the reading.</param>
    /// <returns>All available train categories.</returns>
    Task<IReadOnlyList<TrainCategory>> GetAllTrainCategoriesAsync(CancellationToken cancellationToken = default);
}
