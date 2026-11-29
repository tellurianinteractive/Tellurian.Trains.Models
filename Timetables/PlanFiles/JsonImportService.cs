
namespace Tellurian.Trains.Models.Timetables.Json;

/// <summary>
/// Service for importing a plan from a plan file.
/// </summary>
/// <param name="source">The source file containing the JSON data to import.</param>
public sealed class JsonImportService(FileInfo source) : IImportService
{
    private readonly FileInfo _source = source;

    /// <summary>
    /// Imports a plan from a plan file asynchronously.
    /// </summary>
    /// <param name="name">The expected name of the plan. If provided and non-empty,
    /// validates that the imported plan has a matching name.</param>
    /// <param name="cancellationToken">Cancels the import.</param>
    /// <returns>A task that represents the asynchronous import operation. The task result contains an ImportResult object with
    /// the imported plan and status information.</returns>
    public async Task<ImportResult<Plan>> ImportPlanAsync(string name, CancellationToken cancellationToken = default)
    {
        try
        {
            if (!_source.Exists)
            {
                return ImportResult<Plan>.Failure(Message.System($"File not found: {_source.FullName}"));
            }

            await using var stream = _source.OpenRead();
            var plan = await PlanFile.ReadAsync(stream, cancellationToken).ConfigureAwait(false);

            if (!string.IsNullOrEmpty(name) && plan.Name != name)
            {
                return ImportResult<Plan>.Failure(
                    Message.System($"Schedule name mismatch: expected '{name}', got '{plan.Name}'"));
            }

            return ImportResult<Plan>.Success(plan);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (PlanFileException ex)
        {
            return ImportResult<Plan>.Failure(Message.System(ex.Message));
        }
        catch (Exception ex)
        {
            return ImportResult<Plan>.Failure(Message.System($"{ex.GetType().Name}: {ex.Message}"));
        }
    }
}
