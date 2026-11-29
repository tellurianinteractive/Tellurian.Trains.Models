namespace Tellurian.Trains.Models.Timetables;

/// <summary>
/// Defines a service for importing a whole plan from a source given when the service is made: a plan file, a database.
/// </summary>
public interface IImportService
{
    /// <summary>
    /// Imports a plan asynchronously.
    /// </summary>
    /// <param name="name">The name identifying the plan in the source.</param>
    /// <param name="cancellationToken">Cancels the import.</param>
    /// <returns>An <see cref="ImportResult{T}"/> containing the imported <see cref="Plan"/> and any validation messages.</returns>
    Task<ImportResult<Plan>> ImportPlanAsync(string name, CancellationToken cancellationToken = default);
}
