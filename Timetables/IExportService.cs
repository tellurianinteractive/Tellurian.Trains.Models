namespace Tellurian.Trains.Models.Timetables;

/// <summary>
/// Exports a whole plan to a destination given when the service is made: a JSON file, a database. For writing to a
/// stream in a chosen format, see <see cref="IExporter{T}"/>.
/// </summary>
public interface IExportService
{
    /// <summary>Exports <paramref name="plan"/>; the result says whether it succeeded, with messages if not.</summary>
    /// <param name="plan">The <see cref="Plan"/> to export.</param>
    /// <param name="cancellationToken">Cancels the export.</param>
    Task<ExportResult<Plan>> ExportPlanAsync(Plan plan, CancellationToken cancellationToken = default);
}
