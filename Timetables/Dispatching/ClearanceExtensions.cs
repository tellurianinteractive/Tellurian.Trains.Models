
namespace Tellurian.Trains.Models.Timetables;

/// <summary>
/// The clearances dispatchers give trains: the rules behind a station's dispatch list.
/// </summary>
public static class ClearanceExtensions
{
    extension(Train train)
    {
        /// <summary>
        /// The clearances the train needs at <paramref name="location"/>, in run order.
        /// </summary>
        /// <remarks>
        /// <para>
        /// How many clearances a call needs is decided by the plan's dispatch list layout
        /// (<see cref="GeneralSettings.DispatchListLayout"/>), never by whether the train stops or by its times: a
        /// train that arrives and departs needs an arrival and a departure (<see cref="DispatchListLayout.TwoRows"/>),
        /// or one clearance at the departure time (<see cref="DispatchListLayout.Compact"/>,
        /// <see cref="ClearanceKind.ArrivalAndDeparture"/>), whether it stops, stands without stopping or runs
        /// straight through. The train's first call has no arrival to clear and its last no departure. A shunting
        /// task needs one, at the time the work starts.
        /// </para>
        /// <para>
        /// Trains running past are included, regardless of the location's <c>HidePassings</c> setting: a
        /// dispatcher clears every train through their station.
        /// </para>
        /// </remarks>
        /// <param name="location">The location the clearances are given at.</param>
        /// <param name="settings">The operating period.</param>
        /// <param name="plan">The plan, whose driver duties decide which trains run in the first session.
        /// Omit it and only the train's own start does.</param>
        /// <param name="isRemote">Whether <paramref name="location"/> is worked from afar by the dispatcher.</param>
        public IEnumerable<Clearance> ClearancesAt(OperationLocation location, SessionsSettings settings, Plan? plan = null, bool isRemote = false)
        {
            location = location.ValueOrException(nameof(location));
            var startsBeforeFirstSession = StartsBeforeFirstSession(train, plan);
            return train.ClearancesAt(location, settings, startsBeforeFirstSession, isRemote);
        }

        // The plan's dispatch list layout, from the train's timetable; the default where it has none.
        private DispatchListLayout RowLayout => train.Timetable?.Settings.General.DispatchListLayout ?? DispatchListLayout.TwoRows;

        private IEnumerable<Clearance> ClearancesAt(OperationLocation location, SessionsSettings settings, bool startsBeforeFirstSession, bool isRemote)
        {
            var layout = train.RowLayout;
            var calls = train.CallsInRunOrder;
            for (var i = 0; i < calls.Count; i++)
            {
                var call = calls[i];
                if (!call.OperationLocation.Equals(location)) continue;

                if (call == train.ShuntingCall)
                    yield return Create(call, ClearanceKind.ShuntingTask, call.Arrival, sole: true);
                else if (i == 0)
                    yield return Create(call, ClearanceKind.Departure, call.Departure, sole: true);
                else if (i == calls.Count - 1)
                    yield return Create(call, ClearanceKind.Arrival, call.Arrival, sole: true);
                else if (layout == DispatchListLayout.Compact)
                    yield return Create(call, ClearanceKind.ArrivalAndDeparture, call.Departure, sole: true);
                else
                {
                    yield return Create(call, ClearanceKind.Arrival, call.Arrival, sole: false);
                    yield return Create(call, ClearanceKind.Departure, call.Departure, sole: false);
                }
            }

            Clearance Create(StationCall call, ClearanceKind kind, Time time, bool sole) =>
                CreateClearance(train, call, kind, time, sole, isRemote, settings, startsBeforeFirstSession);
        }
    }

    extension(OperationLocation station)
    {
        /// <summary>
        /// Every clearance the dispatcher at <paramref name="station"/> gives over the whole operating day, in time
        /// order: at the station itself, and at the locations it works from afar (see <c>LocationsDispatchedBy</c>),
        /// among them those worked by a train controller sitting at the station (<c>TrainControllersAt</c>).
        /// </summary>
        /// <remarks>
        /// <para>
        /// A clearance at a remote location directly beside the train's own call at the station is left out: the
        /// dispatcher sets that route when clearing the train in or out of the station. A call elsewhere in the run —
        /// a train from the station that comes back through the junction after turning, or one that never calls at
        /// the station at all — is a clearance of its own. Simultaneous clearances are ordered arrivals (and shunting
        /// tasks) first, since a train pulling in has to be cleared in before the platform is given away, then by train.
        /// </para>
        /// <para>
        /// The rows of a train controller sitting at the station are those the controller handles
        /// (<c>train.TrainControllerClearances</c>, the rule the loco driver's notes come from too): every report phoned
        /// in from a location it works, even right beside the station, and at a junction elsewhere where the train
        /// comes off or goes onto its line. The timetable whose train controllers count is the plan's, else that of the
        /// trains; without either, only the layout's remote locations are covered.
        /// </para>
        /// </remarks>
        /// <param name="trains">The timetable's trains.</param>
        /// <param name="settings">The operating period.</param>
        /// <param name="plan">See <c>ClearancesAt</c>.</param>
        public IReadOnlyList<Clearance> Clearances(IEnumerable<Train> trains, SessionsSettings settings, Plan? plan = null)
        {
            station = station.ValueOrException(nameof(station));
            trains = trains.ValueOrException(nameof(trains));
            var trainList = trains.ToList();
            var timetable = plan?.Timetable ?? trainList.Select(train => (Timetable?)train.Timetable).FirstOrDefault(t => t is not null);
            var layout = station.Layout;
            IReadOnlyList<OperationLocation> dispatched =
                station is not Station dispatcher ? [station] :
                timetable is not null ? timetable.LocationsDispatchedBy(dispatcher) :
                layout is not null ? layout.LocationsDispatchedBy(dispatcher) :
                [station];
            var starting = plan?.TrainsStartingBeforeFirstSession;
            IReadOnlyList<TrainController> seated = timetable is not null && station is Station seat ? timetable.TrainControllersAt(seat) : [];
            return Ordered(dispatched
                .Where(location => timetable?.IsWorkedByTrainController(location) != true)
                .SelectMany(location => ClearancesOfAllAt(location, trainList, settings, starting, isRemote: !location.Equals(station))
                    .Where(clearance => !clearance.IsRemote || !IsNextToCallAt(clearance.Call, station)))
                .Concat(TrainControllerClearancesOf(seated, trainList, settings, starting)));
        }
    }

    extension(Timetable timetable)
    {
        /// <summary>
        /// Every clearance <paramref name="controller"/> gives over the whole operating day, in time order: the calls it
        /// handles (<c>train.TrainControllerClearances</c>, the rule the loco driver's notes come from too), at each
        /// location it works (<c>LocationsWorkedBy</c>) and at the junctions where a train comes off or goes onto its
        /// line, from arrivals reported to permissions to run on. A train the controller handles both coming and going
        /// is set out as the dispatch list layout says (<see cref="GeneralSettings.DispatchListLayout"/>), as on a
        /// station's list, whether it stands or runs through. All of them are remote (<see cref="Clearance.IsRemote"/>),
        /// since the controller works them by telephone. Ordered as <c>station.Clearances(...)</c>.
        /// </summary>
        /// <remarks>
        /// For a controller with a dispatch list of its own (<c>HasDispatchListOfItsOwn</c>). The rows of a controller
        /// sitting at a station are already on that station's list (<c>station.Clearances(...)</c>); printing them
        /// again here would tell two people to clear the same trains.
        /// </remarks>
        /// <param name="controller">The train controller.</param>
        /// <param name="settings">The operating period.</param>
        /// <param name="plan">See <c>ClearancesAt</c>.</param>
        public IReadOnlyList<Clearance> Clearances(TrainController controller, SessionsSettings settings, Plan? plan = null)
        {
            timetable = timetable.ValueOrException(nameof(timetable));
            controller = controller.ValueOrException(nameof(controller));
            var starting = plan?.TrainsStartingBeforeFirstSession;
            return Ordered(TrainControllerClearancesOf([controller], [.. timetable.Trains], settings, starting));
        }
    }

    // The clearances of all the trains at one location; the trains starting before the first session are worked out
    // once by the caller, from the plan's driver duties where there is a plan.
    private static IEnumerable<Clearance> ClearancesOfAllAt(OperationLocation location, IReadOnlyList<Train> trains, SessionsSettings settings, IReadOnlySet<Train>? startingBeforeFirstSession, bool isRemote) =>
        trains.SelectMany(train => train.ClearancesAt(location, settings,
            startingBeforeFirstSession?.Contains(train) ?? StartsBeforeFirstSession(train, null), isRemote));

    // The rows of the calls the controllers given handle (TrainControllerRows), all remote, since a controller works
    // them by telephone.
    private static IEnumerable<Clearance> TrainControllerClearancesOf(IReadOnlyList<TrainController> controllers, IReadOnlyList<Train> trains, SessionsSettings settings, IReadOnlySet<Train>? startingBeforeFirstSession) =>
        controllers.Count == 0 ? [] :
        trains.SelectMany(train =>
        {
            var startsBeforeFirstSession = startingBeforeFirstSession?.Contains(train) ?? StartsBeforeFirstSession(train, null);
            return train.TrainControllerRows(train.RowLayout)
                .Where(row => controllers.Contains(row.Controller))
                .Select(row => CreateClearance(train, row.Call, row.Kind, TimeOf(row), row.IsSole, isRemote: true, settings, startsBeforeFirstSession));
        });

    private static Time TimeOf(TrainControllerClearance row) =>
        row.Kind is ClearanceKind.Arrival ? row.Call.Arrival : row.Call.Departure;

    private static Clearance CreateClearance(Train train, StationCall call, ClearanceKind kind, Time time, bool sole, bool isRemote, SessionsSettings settings, bool startsBeforeFirstSession) =>
        new(call, kind, time, train.Sessions.ShiftedWithinPeriod(time.Value.Days, settings.UseDaysInsteadOfSessionNumbers, settings.MaxNumberOfSessions))
        {
            IsSole = sole,
            IsRemote = isRemote,
            // What lies before the meeting begins was never worked on the first session, and a clearance after
            // midnight is reached on the first session only by the period wrapping round.
            IsOutsideFirstSession = train.Timetable?.Settings.General.FirstSessionStart > TimeSpan.Zero &&
                (time.Value.Days > 0 || startsBeforeFirstSession),
        };

    private static List<Clearance> Ordered(IEnumerable<Clearance> clearances) =>
        [
            .. clearances
                .OrderBy(clearance => clearance.TimeOfDay)
                .ThenBy(clearance => clearance.Kind is ClearanceKind.Arrival or ClearanceKind.ShuntingTask ? 0 : 1)
                .ThenBy(clearance => clearance.Call.Train.IdentityWithCompany, StringComparer.CurrentCulture)
        ];

    private static bool StartsBeforeFirstSession(Train train, Plan? plan)
    {
        if (plan is not null) return plan.StartsBeforeFirstSession(train);
        var firstSessionStart = train.Timetable?.Settings.General.FirstSessionStart ?? TimeSpan.Zero;
        return firstSessionStart > TimeSpan.Zero && train.StartsBefore(firstSessionStart);
    }

    private static bool IsNextToCallAt(StationCall call, OperationLocation station)
    {
        var calls = call.Train.CallsInRunOrder;
        var index = -1;
        for (var i = 0; i < calls.Count; i++) if (calls[i] == call) index = i;
        return (index > 0 && calls[index - 1].OperationLocation.Equals(station)) ||
               (index >= 0 && index < calls.Count - 1 && calls[index + 1].OperationLocation.Equals(station));
    }
}
