using Microsoft.EntityFrameworkCore;

namespace Tellurian.Trains.Models.Timetables.Database;

/// <summary>
/// Reads a plan saved by <see cref="DatabaseExportService"/> back from the database.
/// </summary>
/// <param name="options">The database context options used to create the <see cref="PlanDbContext"/>.</param>
public sealed class DatabaseImportService(DbContextOptions<PlanDbContext> options) : IImportService
{
    private readonly DbContextOptions<PlanDbContext> _options = options;

    /// <summary>Reads the plan named <paramref name="name"/>.</summary>
    /// <param name="name">The name of the plan.</param>
    /// <param name="cancellationToken">Cancels the reading.</param>
    public async Task<ImportResult<Plan>> ImportPlanAsync(string name, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(name);
        await using var context = new PlanDbContext(_options);
        var plan = await context.ReadPlanAsync(name, cancellationToken).ConfigureAwait(false);
        return plan is null
            ? ImportResult<Plan>.Failure(Message.Error($"There is no plan named '{name}'."))
            : ImportResult<Plan>.Success(plan);
    }
}
