namespace Tellurian.Trains.Models.Timetables;

/// <summary>
/// Which calls of a train the train controllers handle, and how (<see cref="TrainControllerClearance"/>): the one rule
/// behind the loco driver's notes (<c>call.TrainControllerNotes</c>) and the controller's dispatch list
/// (<c>timetable.Clearances(controller, ...)</c>, and the list of the station a controller sits at).
/// </summary>
/// <remarks>
/// <para>
/// At every location a controller works (<c>timetable.TrainControllerOf(location)</c>) the driver reports arriving
/// and asks for permission before leaving, to the next location the same controller works or else the next dispatch
/// endpoint (<c>timetable.IsDispatchEndpoint(location)</c>). The train stands where it stops
/// (<see cref="StationCall.IsStop"/>) or where its arrival and departure differ, a waiting time without a stop, and
/// the driver then reports arriving and asks for permission, in two calls; only a train that does not stop and has
/// the same arrival and departure runs straight through, and reports passing and asks to run on in one call. The
/// train's first call has no arrival and its last no departure. A shunting task involves no controller: it gets
/// neither notes nor rows.
/// </para>
/// <para>
/// At a dispatch endpoint outside the controller's line where the train comes off it or goes onto it — the junction
/// — the driver reports to the controller of the nearest dispatch endpoint in the run on that side, as calls at
/// other locations between them (a halt, a block post) are not where anybody clears trains: the arrival or passing
/// of a train coming off the line, and the permission to run onto it. Not where the station dispatching the junction
/// (<c>timetable.DispatchingStationOf(location)</c>: the junction itself, or the station working it from afar) is
/// the one the controller sits at: its dispatcher clears the train there, as every other. A location that is not a
/// dispatch endpoint gets nothing.
/// </para>
/// <para>
/// The controller's dispatch list sets the calls out as a station's list does (<c>TrainControllerRows</c>,
/// <see cref="DispatchListLayout"/>): the rows follow the plan's layout, the notes whether the train stands.
/// </para>
/// </remarks>
public static class TrainControllerClearanceExtensions
{
    extension(Train train)
    {
        /// <summary>
        /// Every call of the train a train controller handles, and how, in run order. See
        /// <see cref="TrainControllerClearanceExtensions"/>.
        /// </summary>
        public IReadOnlyList<TrainControllerClearance> TrainControllerClearances
        {
            get
            {
                if (train?.Timetable is not { } timetable || timetable.TrainControllers.Count == 0) return [];
                var calls = train.CallsInRunOrder;
                return [.. Enumerable.Range(0, calls.Count).SelectMany(index => ClearancesAt(timetable, calls, index))];
            }
        }

        /// <summary>
        /// The rows the train controllers' dispatch lists hold for the train, in run order: the calls of
        /// <c>TrainControllerClearances</c>, set out as <paramref name="layout"/> says. A train a controller handles
        /// both coming and going gets an arrival row and a departure row, or one
        /// <see cref="ClearanceKind.ArrivalAndDeparture"/> row, whether it stands or runs through; never a
        /// <see cref="ClearanceKind.PassThrough"/>.
        /// </summary>
        /// <param name="layout">The plan's dispatch list layout.</param>
        internal IReadOnlyList<TrainControllerClearance> TrainControllerRows(DispatchListLayout layout)
        {
            if (train?.Timetable is not { } timetable || timetable.TrainControllers.Count == 0) return [];
            var calls = train.CallsInRunOrder;
            return [.. Enumerable.Range(0, calls.Count).SelectMany(index => RowsAt(timetable, calls, index, layout))];
        }
    }

    extension(StationCall call)
    {
        /// <summary>
        /// What the train controllers handle at this call, and how (<c>train.TrainControllerClearances</c>).
        /// </summary>
        public IReadOnlyList<TrainControllerClearance> TrainControllerClearances
        {
            get
            {
                call = call.ValueOrException(nameof(call));
                if (call.Train is not { } train || train.Timetable is not { } timetable || timetable.TrainControllers.Count == 0) return [];

                // By reference: a train can hold two calls that compare equal, and only identity says which of them
                // this one is.
                var calls = train.CallsInRunOrder;
                for (var i = 0; i < calls.Count; i++)
                    if (ReferenceEquals(calls[i], call)) return ClearancesAt(timetable, calls, i);
                return [];
            }
        }
    }

    // What the controllers handle at one call, as the loco driver phones it in: a train that stands (an announced
    // stop, or waiting time without one) reports arriving and asks before leaving; one running straight through
    // reports passing, asking to run on in the same call where the controller handles its going too.
    private static List<TrainControllerClearance> ClearancesAt(Timetable timetable, IReadOnlyList<StationCall> calls, int index)
    {
        var isFirst = index == 0;
        var isLast = index == calls.Count - 1;
        var call = calls[index];
        var runsThrough = !isFirst && !isLast && !call.IsStop && call.Arrival.Equals(call.Departure);
        return
        [
            .. HandlingsAt(timetable, calls, index).SelectMany(handling => runsThrough
                ? [new(call, handling.Controller, ClearanceKind.PassThrough, handling.RunsTo) { IsSole = true }]
                : SidesOf(handling)),
        ];
    }

    // The controllers' dispatch-list rows of one call: as a station's list sets the call out
    // (DispatchListLayout), for the sides of it each controller handles.
    private static List<TrainControllerClearance> RowsAt(Timetable timetable, IReadOnlyList<StationCall> calls, int index, DispatchListLayout layout)
    {
        var call = calls[index];
        return
        [
            .. HandlingsAt(timetable, calls, index).SelectMany(handling =>
                layout == DispatchListLayout.Compact && handling.Sides == Sides.Both
                    ? [new(call, handling.Controller, ClearanceKind.ArrivalAndDeparture, handling.RunsTo) { IsSole = true }]
                    : SidesOf(handling)),
        ];
    }

    // An arrival reported where the controller handles the train coming, and a permission to run on where it handles
    // the train going: where it handles only one of them (the train's first or last call, or one side of a junction)
    // that one is all there is.
    private static List<TrainControllerClearance> SidesOf(Handling handling)
    {
        var isSole = handling.Sides != Sides.Both;
        List<TrainControllerClearance> result = [];
        if (handling.Sides.HasFlag(Sides.Arrival)) result.Add(new(handling.Call, handling.Controller, ClearanceKind.Arrival, null) { IsSole = isSole });
        if (handling.Sides.HasFlag(Sides.Departure)) result.Add(new(handling.Call, handling.Controller, ClearanceKind.Departure, handling.RunsTo) { IsSole = isSole });
        return result;
    }

    // Which controllers handle the call, and which sides of it: at a location a controller works, both (less what the
    // train's first or last call lacks); at the junction, the train coming off the line on one side and going onto it
    // on the other. Not a shunting task, which involves no controller.
    private static List<Handling> HandlingsAt(Timetable timetable, IReadOnlyList<StationCall> calls, int index)
    {
        var call = calls[index];
        var location = call.OperationLocation;
        if (calls.Count < 2 || ReferenceEquals(call, call.Train.ShuntingCall)) return [];

        var isFirst = index == 0;
        var isLast = index == calls.Count - 1;
        var coming = isFirst ? Sides.None : Sides.Arrival;
        var going = isLast ? Sides.None : Sides.Departure;

        if (timetable.TrainControllerOf(location) is { } controller)
            return [new(call, controller, coming | going, isLast ? null : RunsTo(controller))];

        if (!timetable.IsDispatchEndpoint(location)) return [];
        var comingFrom = isFirst ? null : JunctionController(NearestEndpoint(-1));
        var goingTo = isLast ? null : JunctionController(NearestEndpoint(+1));
        if (comingFrom is not null && comingFrom.Equals(goingTo)) return [new(call, comingFrom, Sides.Both, RunsTo(comingFrom))];
        List<Handling> result = [];
        if (comingFrom is not null) result.Add(new(call, comingFrom, Sides.Arrival, null));
        if (goingTo is not null) result.Add(new(call, goingTo, Sides.Departure, RunsTo(goingTo)));
        return result;

        // The nearest dispatch endpoint in the run on one side of this call, skipping the calls between where nobody
        // clears trains; null where there is none.
        OperationLocation? NearestEndpoint(int step)
        {
            for (var i = index + step; i >= 0 && i < calls.Count; i += step)
                if (timetable.IsDispatchEndpoint(calls[i].OperationLocation)) return calls[i].OperationLocation;
            return null;
        }

        // The controller working that endpoint, where the driver speaks to it here: not where the station dispatching
        // this location, itself or the one working it from afar, is the one the controller sits at.
        TrainController? JunctionController(OperationLocation? endpoint) =>
            endpoint is not null && timetable.TrainControllerOf(endpoint) is { } other && !SitsAtDispatchingStation(other) ? other : null;

        bool SitsAtDispatchingStation(TrainController worker) =>
            timetable.StationOf(worker) is { } seat && seat.Equals(timetable.DispatchingStationOf(location));

        // The next location in the run the same controller works, or else the next dispatch endpoint; the end of the
        // run where there is neither.
        OperationLocation RunsTo(TrainController worker)
        {
            for (var i = index + 1; i < calls.Count; i++)
            {
                var next = calls[i].OperationLocation;
                if (worker.Equals(timetable.TrainControllerOf(next)) || timetable.IsDispatchEndpoint(next)) return next;
            }
            return calls[^1].OperationLocation;
        }
    }

    // The sides of a call a controller handles: the train coming, going, or both.
    [Flags]
    private enum Sides
    {
        None = 0,
        Arrival = 1,
        Departure = 2,
        Both = Arrival | Departure,
    }

    // One controller's part in a call: which sides it handles, and where it lets the train run to when it handles the
    // going (null otherwise).
    private sealed record Handling(StationCall Call, TrainController Controller, Sides Sides, OperationLocation? RunsTo);
}
