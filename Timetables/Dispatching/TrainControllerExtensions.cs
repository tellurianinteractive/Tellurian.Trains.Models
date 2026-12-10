namespace Tellurian.Trains.Models.Timetables;

/// <summary>
/// The train controllers of a timetable (<see cref="Timetable.TrainControllers"/>): adding them, where they sit, the
/// locations they work and the number they are rung on.
/// </summary>
/// <remarks>
/// Everything is read through the ids the planner keeps (<see cref="TrainController.StationId"/>,
/// <see cref="LocationPlanning.TrainControllerId"/>), and in force only where the model allows it: a controller sits
/// only at a manned station, and works only a location that can be worked from afar. What is not in force is kept,
/// and reported by the validation (<c>ValidationErrorType.TrainControllerIgnored</c>). Remove a controller with
/// <c>plan.TryDelete(controller)</c>.
/// </remarks>
public static class TrainControllerExtensions
{
    extension(OperationLocation location)
    {
        /// <summary>
        /// Whether a train controller can work this location: where it could also be controlled from a
        /// manned station (<c>CanBeControlled</c>: a signal controlled location, an industrial area or an
        /// unmanned station), except a block post, which has no route of its own to clear and stays part of
        /// the line (<c>IsBlockPost</c>).
        /// </summary>
        public bool CanBeWorkedByTrainController =>
            location is not null && location.CanBeControlled && !location.IsBlockPost;
    }

    extension(Timetable timetable)
    {
        /// <summary>The train controller with <paramref name="id"/>, or <c>null</c>.</summary>
        /// <param name="id">The <see cref="TrainController.Id"/>, or <c>null</c> for none.</param>
        public TrainController? FindTrainController(int? id) =>
            id is int controllerId ? timetable.TrainControllers.FirstOrDefault(c => c.Id == controllerId) : null;

        /// <summary>
        /// Adds a train controller named <paramref name="name"/> to <see cref="Timetable.TrainControllers"/>,
        /// with an id no other controller has, and returns it.
        /// </summary>
        /// <param name="name">What the controller is called.</param>
        public TrainController CreateTrainController(string name)
        {
            timetable = timetable.ValueOrException(nameof(timetable));
            var controller = new TrainController
            {
                Id = timetable.TrainControllers.Select(c => c.Id).DefaultIfEmpty(0).Max() + 1,
                Name = name ?? string.Empty,
            };
            timetable.TrainControllers.Add(controller);
            return controller;
        }

        /// <summary>
        /// The train controller who works <paramref name="location"/> in this meeting
        /// (<see cref="LocationPlanning.TrainControllerId"/>), or <c>null</c>: also where one is chosen but
        /// the location cannot be worked so (<c>CanBeWorkedByTrainController</c>).
        /// </summary>
        /// <param name="location">The location in question.</param>
        public TrainController? TrainControllerOf(OperationLocation location) =>
            location is not null && location.CanBeWorkedByTrainController &&
            timetable.FindPlanningOf(location.Id) is { TrainControllerId: { } id }
                ? timetable.FindTrainController(id)
                : null;

        /// <summary>Whether a train controller works <paramref name="location"/> in this meeting (<c>TrainControllerOf</c>).</summary>
        /// <param name="location">The location in question.</param>
        public bool IsWorkedByTrainController(OperationLocation location) => timetable.TrainControllerOf(location) is not null;

        /// <summary>
        /// Has <paramref name="controller"/> work <paramref name="location"/>, or no controller where it is
        /// <c>null</c>. Refused, returning <c>false</c> and changing nothing, where the location cannot be
        /// worked by a train controller (<c>CanBeWorkedByTrainController</c>) or the controller is not one of
        /// this timetable's. Dispatch stretches follow the train controllers, so generate them again
        /// afterwards (<c>timetable.CreateDispatchStretches()</c>).
        /// </summary>
        /// <param name="location">The location to be worked.</param>
        /// <param name="controller">The train controller, or <c>null</c> for none.</param>
        public bool SetTrainController(OperationLocation location, TrainController? controller)
        {
            ArgumentNullException.ThrowIfNull(location);
            if (controller is null)
            {
                if (timetable.FindPlanningOf(location.Id) is { } planning) planning.TrainControllerId = null;
                return true;
            }
            if (!location.CanBeWorkedByTrainController || !timetable.TrainControllers.Contains(controller)) return false;
            timetable.EnsurePlanningOf(location).TrainControllerId = controller.Id;
            return true;
        }

        /// <summary>
        /// The manned station <paramref name="controller"/> sits at, or <c>null</c> for a desk of its own: also
        /// where the station named is no longer a manned station of the layout.
        /// </summary>
        /// <param name="controller">The train controller in question.</param>
        public Station? StationOf(TrainController controller) =>
            controller?.StationId is int id &&
            timetable.Layout.OperationLocations.FirstOrDefault(l => l.Id == id) is Station { IsManned: true } station
                ? station
                : null;

        /// <summary>
        /// Seats <paramref name="controller"/> at <paramref name="station"/>, or at a desk of its own where it is
        /// <c>null</c>. Refused, returning <c>false</c> and changing nothing, where the station is not a manned
        /// station of the layout.
        /// </summary>
        /// <param name="controller">The train controller to seat.</param>
        /// <param name="station">The manned station, or <c>null</c> for a desk of its own.</param>
        public bool SetStation(TrainController controller, Station? station)
        {
            ArgumentNullException.ThrowIfNull(controller);
            if (station is not null && (!station.IsManned || !timetable.Layout.OperationLocations.Contains(station))) return false;
            controller.StationId = station?.Id;
            return true;
        }

        /// <summary>
        /// The number <paramref name="controller"/> is rung on: its own (<see cref="TrainController.PhoneNumber"/>),
        /// else that of the station it sits at (<see cref="LocationPlanning.PhoneNumber"/>), since whoever rings
        /// the station reaches the controller there. <c>null</c> where neither is known.
        /// </summary>
        /// <param name="controller">The train controller in question.</param>
        public int? PhoneNumberOf(TrainController controller) =>
            controller is null ? null :
            controller.PhoneNumber ?? (timetable.StationOf(controller) is { } station ? timetable.PlanningOf(station).PhoneNumber : null);

        /// <summary>The locations <paramref name="controller"/> works (<c>TrainControllerOf</c>), in layout order.</summary>
        /// <param name="controller">The train controller in question.</param>
        public IReadOnlyList<OperationLocation> LocationsWorkedBy(TrainController controller) =>
            controller is null ? [] :
            [.. timetable.Layout.OperationLocations.Where(location => controller.Equals(timetable.TrainControllerOf(location)))];

        /// <summary>
        /// The train controllers sitting at <paramref name="station"/> (<c>StationOf</c>): the trains at the
        /// locations they work are on the station's dispatch list (<c>LocationsDispatchedBy(Station)</c>).
        /// </summary>
        /// <param name="station">The station in question.</param>
        public IReadOnlyList<TrainController> TrainControllersAt(Station station) =>
            station is null ? [] :
            [.. timetable.TrainControllers.Where(controller => station.Equals(timetable.StationOf(controller)))];

        /// <summary>
        /// Whether <paramref name="controller"/> has a dispatch list of its own: it sits at a desk of its own
        /// rather than at a station (<c>StationOf</c>). A controller at a station has none, since the station's
        /// list already carries the trains at the locations it works, and printing them twice would tell two
        /// people to clear the same trains.
        /// </summary>
        /// <param name="controller">The train controller in question.</param>
        public bool HasDispatchListOfItsOwn(TrainController controller) =>
            controller is not null && timetable.StationOf(controller) is null;

        /// <summary>The train controllers with a dispatch list of their own (<c>HasDispatchListOfItsOwn</c>), in catalogue order.</summary>
        public IReadOnlyList<TrainController> TrainControllersWithDispatchListOfTheirOwn =>
            [.. timetable.TrainControllers.Where(timetable.HasDispatchListOfItsOwn)];
    }
}
