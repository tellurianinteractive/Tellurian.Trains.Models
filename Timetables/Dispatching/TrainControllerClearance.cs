namespace Tellurian.Trains.Models.Timetables;

/// <summary>
/// One call of a train that a train controller handles, and how: the single rule
/// (<c>train.TrainControllerClearances</c>) behind both the loco driver's notes to phone the controller
/// (<c>call.TrainControllerNotes</c>) and the rows of the controller's dispatch list
/// (<c>timetable.Clearances(controller, ...)</c>), so the two always agree on who handles which call.
/// </summary>
/// <param name="Call">The call the controller handles.</param>
/// <param name="Controller">The train controller the loco driver phones.</param>
/// <param name="Kind">
/// What the driver phones about: an arrival reported, a permission to run on asked for (<see cref="ClearanceKind.Departure"/>),
/// a passing reported, with a permission asked for where <paramref name="RunsTo"/> is given
/// (<see cref="ClearanceKind.PassThrough"/>); never a shunting task, which involves no controller. A row of the
/// controller's dispatch list (<c>TrainControllerRows</c>) is never a passing: a train handled both coming and going
/// has an arrival row and a departure row, or one <see cref="ClearanceKind.ArrivalAndDeparture"/> row.
/// </param>
/// <param name="RunsTo">
/// The location the train may run to once the controller allows it; <c>null</c> where the driver asks for nothing,
/// as when reporting an arrival, or passing the junction where the train leaves the controller's line.
/// </param>
public sealed record TrainControllerClearance(StationCall Call, TrainController Controller, ClearanceKind Kind, OperationLocation? RunsTo)
{
    /// <summary>
    /// True when this is the controller's only clearance of the train at the call, standing for everything done
    /// with the train there (see <see cref="Clearance.IsSole"/>): a passing, a compact row, or the one side of the
    /// call it handles, as at the train's first or last call or at a junction.
    /// </summary>
    public bool IsSole { get; init; }
}
