using Microsoft.EntityFrameworkCore;

namespace Tellurian.Trains.Models.Timetables.Database;

/// <summary>Reading a whole plan from a <see cref="PlanDbContext"/>.</summary>
public static class PlanDbContextExtensions
{
    extension(PlanDbContext context)
    {
        /// <summary>
        /// The plan named <paramref name="name"/> with all it holds, or null when there is none. Each part of the plan
        /// is loaded with a query of its own into the same context, which joins them; then the plan is reconciled as
        /// one read from a file is.
        /// </summary>
        public async Task<Plan?> ReadPlanAsync(string name, CancellationToken cancellationToken = default)
        {
            var plan = await context.Plans
                .Include(p => p.Timetable).ThenInclude(t => t.Layout)
                .SingleOrDefaultAsync(p => p.Name == name, cancellationToken).ConfigureAwait(false);
            if (plan is null) return null;

            var planId = plan.Id;
            var timetableId = plan.TimetableId;
            var layoutId = plan.Timetable.LayoutId;

            await context.Regions.Where(r => EF.Property<int>(r, "LayoutId") == layoutId).LoadAsync(cancellationToken).ConfigureAwait(false);
            await context.OperationLocations.Where(l => l.LayoutId == layoutId).Include(l => l.Tracks).LoadAsync(cancellationToken).ConfigureAwait(false);
            await context.Stations.Where(s => s.LayoutId == layoutId).Include(s => s.Regions).LoadAsync(cancellationToken).ConfigureAwait(false);
            await context.TrackStretches.Where(s => s.LayoutId == layoutId).LoadAsync(cancellationToken).ConfigureAwait(false);

            await context.Companies.Where(c => c.TimetableId == timetableId).LoadAsync(cancellationToken).ConfigureAwait(false);
            await context.TimetableStretches.Where(s => EF.Property<int>(s, "TimetableId") == timetableId).Include(s => s.Stretches).LoadAsync(cancellationToken).ConfigureAwait(false);
            await context.DispatchStretches.Where(s => EF.Property<int>(s, "TimetableId") == timetableId).Include(s => s.Stretches).LoadAsync(cancellationToken).ConfigureAwait(false);
            await context.TrainCategories.Where(c => EF.Property<int>(c, "TimetableId") == timetableId).LoadAsync(cancellationToken).ConfigureAwait(false);
            await context.Set<CargoFlowOptions>().Where(o => EF.Property<int>(o, "TimetableId") == timetableId).LoadAsync(cancellationToken).ConfigureAwait(false);
            await context.Trains.Where(t => t.TimetableId == timetableId).LoadAsync(cancellationToken).ConfigureAwait(false);
            await context.StationCalls.Where(c => c.Train.TimetableId == timetableId).Include(c => c.Notes).LoadAsync(cancellationToken).ConfigureAwait(false);
            await context.TrainParts.Where(p => p.From.Train.TimetableId == timetableId).LoadAsync(cancellationToken).ConfigureAwait(false);

            await context.ScheduledObjects.Where(o => o.PlanId == planId).Include(o => o.Units).Include(o => o.ScheduleAssignments).LoadAsync(cancellationToken).ConfigureAwait(false);
            await context.Schedules.Where(s => s.PlanId == planId).LoadAsync(cancellationToken).ConfigureAwait(false);
            await context.DriverDuties.Where(d => d.PlanId == planId).Include(d => d.Parts).Include(d => d.Notes).LoadAsync(cancellationToken).ConfigureAwait(false);

            // The lists in the order they were saved in; the plan is then no longer tracked.
            ListPositions.RestoreAndDetach(context.ChangeTracker);
            // What the layout refers to by id in its JSON columns: the location of a layout drawing's module, the station a
            // lock key is held at.
            plan.Timetable.Layout.RestoreReferences();
            plan.Reconcile();
            return plan;
        }
    }
}
