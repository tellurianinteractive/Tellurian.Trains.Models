
namespace Tellurian.Trains.Models.Timetables.Json;

/// <summary>
/// Service for the case that an external list of companies is not needed.
/// </summary>
public sealed class EmptyCompaniesService() : ICompaniesService
{
    /// <summary>
    /// Retrieves an empty collection of companies.
    /// </summary>
    /// <param name="cancellationToken">Not used.</param>
    /// <returns>An empty list.</returns>
    public Task<IReadOnlyList<Company>> GetAllCompaniesAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Company>>([]);
}
