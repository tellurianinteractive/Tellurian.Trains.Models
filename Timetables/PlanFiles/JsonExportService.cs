
namespace Tellurian.Trains.Models.Timetables.Json;

/// <summary>
/// Exports a whole plan as a plan file to <paramref name="destination"/>, creating its folder if needed. Written by
/// <see cref="PlanJsonExporter"/>.
/// </summary>
/// <param name="destination">The file to write; replaced if it exists.</param>
public sealed class JsonExportService(FileInfo destination) : IExportService
{
    private readonly PlanJsonExporter _exporter = new();

    /// <inheritdoc/>
    public async Task<ExportResult<Plan>> ExportPlanAsync(Plan plan, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(plan);
        try
        {
            if (destination.Directory is { Exists: false } directory) directory.Create();
            await using var stream = destination.Create();
            return await _exporter.ExportAsync(plan, stream, ExportOptions.Default, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return ExportResult<Plan>.Failure(Message.Error($"{ex.GetType().Name}: {ex.Message}") with { Code = PlanJsonExporter.WriteFailed });
        }
    }
}
