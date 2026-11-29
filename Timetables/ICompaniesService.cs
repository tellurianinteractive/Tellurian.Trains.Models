namespace Tellurian.Trains.Models.Timetables;

/// <summary>
/// Defines a service for retrieving railway company information.
/// </summary>
public interface ICompaniesService
{
    /// <summary>
    /// Retrieves all available railway companies asynchronously.
    /// </summary>
    /// <param name="cancellationToken">Cancels the reading.</param>
    /// <returns>All available companies.</returns>
    Task<IReadOnlyList<Company>> GetAllCompaniesAsync(CancellationToken cancellationToken = default);
}
