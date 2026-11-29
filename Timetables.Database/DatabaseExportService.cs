using Microsoft.EntityFrameworkCore;

namespace Tellurian.Trains.Models.Timetables.Database;

/// <summary>
/// Provides services for exporting a plan to a database using Entity Framework Core.
/// </summary>
/// <remarks>
/// This service implements <see cref="IExportService"/> to persist a plan
/// to any database supported by Entity Framework Core.
/// </remarks>
/// <param name="options">The database context options used to create the <see cref="PlanDbContext"/>.</param>
public sealed class DatabaseExportService(DbContextOptions<PlanDbContext> options) : IExportService
{
    private readonly DbContextOptions<PlanDbContext> _options = options;

    /// <summary>
    /// Exports <paramref name="plan"/> to the database, which holds one plan: whatever it held is replaced.
    /// </summary>
    /// <remarks>
    /// A plan's ids are local to it and are the keys in the database, so a database can't hold two plans. Before
    /// saving, the plan is prepared as for writing to a file (<see cref="Plan"/>'s <c>PrepareForWriting</c>): every
    /// track, call and train part is given an id of its own, and the references by id are brought in line.
    /// </remarks>
    /// <param name="plan">The plan to export.</param>
    /// <param name="cancellationToken">Cancels the export.</param>
    /// <returns>The result of the export, with the exported plan or the error.</returns>
    public async Task<ExportResult<Plan>> ExportPlanAsync(Plan plan, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(plan);

        try
        {
            plan.PrepareForWriting();
            await using var context = new PlanDbContext(_options);
            await context.Database.EnsureDeletedAsync(cancellationToken).ConfigureAwait(false);
            await context.Database.EnsureCreatedAsync(cancellationToken).ConfigureAwait(false);
            context.Plans.Add(plan);
            await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            return ExportResult<Plan>.Success(plan);
        }
        catch (DbUpdateException ex)
        {
            return ExportResult<Plan>.Failure(Message.Error(ex.InnerException?.Message ?? ex.Message) with { Code = "WriteFailed" });
        }
    }
}
