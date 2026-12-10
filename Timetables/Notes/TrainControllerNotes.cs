namespace Tellurian.Trains.Models.Timetables;

/// <summary>The train has arrived: the loco driver reports it to the train controller.</summary>
/// <param name="PhoneNumber">The number the controller is rung on, or <c>null</c> where none is known.</param>
public sealed record ReportArrivalToTrainControllerNote(int? PhoneNumber) : GeneratedNote;

/// <summary>Before leaving, the loco driver asks the train controller for permission to run to the next location.</summary>
/// <param name="PhoneNumber">The number the controller is rung on, or <c>null</c> where none is known.</param>
/// <param name="To">The location the train may run to once the controller allows it.</param>
public sealed record AskTrainControllerForPermissionNote(int? PhoneNumber, OperationLocation To) : GeneratedNote;

/// <summary>
/// The train runs through without standing: the loco driver reports passing and asks the train controller for
/// permission to run on, in one call.
/// </summary>
/// <param name="PhoneNumber">The number the controller is rung on, or <c>null</c> where none is known.</param>
/// <param name="To">The location the train may run to once the controller allows it.</param>
public sealed record ReportPassingAndAskTrainControllerNote(int? PhoneNumber, OperationLocation To) : GeneratedNote;

/// <summary>
/// The train runs through the junction where it leaves the train controller's line: the loco driver reports passing.
/// </summary>
/// <param name="PhoneNumber">The number the controller is rung on, or <c>null</c> where none is known.</param>
public sealed record ReportPassingToTrainControllerNote(int? PhoneNumber) : GeneratedNote;

/// <summary>
/// Derives the notes telling the loco driver to report to the train controller and to ask for permission to run on,
/// from the calls the train controllers handle (<c>call.TrainControllerClearances</c>): at the locations a train
/// controller works, and at the junctions where the controller's line begins. The controller's dispatch list is read
/// from the same rule, so every note has its row there.
/// </summary>
/// <remarks>
/// <para>
/// Under train control nobody is on duty at the locations: the driver phones the controller on arriving and asks for
/// permission before leaving. The train stands where it stops (<see cref="StationCall.IsStop"/>) or where its arrival
/// and departure differ, a waiting time without a stop, and the driver then gets an arrival note and a departure
/// note. Only a train that does not stop and has the same arrival and departure runs straight through: it gets one
/// note reporting the passing and asking to run on; at the junction where the train leaves the controller's line, one
/// reporting the passing only. A shunting task gets no notes, as it involves no controller.
/// </para>
/// <para>
/// The notes are the driver's alone and hold on every session of the call: nobody at the location reads a station
/// list. The number is the controller's (<c>timetable.PhoneNumberOf(controller)</c>); the notes leave it out where
/// none is known.
/// </para>
/// </remarks>
public static class TrainControllerNoteExtensions
{
    /// <summary>
    /// Where the arrival note sits: after the switches are set back (see <c>RestoreSwitchesNoteExtensions</c>), as the
    /// train is reported in once it stands clear of them.
    /// </summary>
    private const int ArrivalDisplayOrder = 170;

    /// <summary>
    /// Where the departure note sits: late, as asking for permission is what comes right before leaving, but before
    /// the switches are set back behind the departed train.
    /// </summary>
    private const int DepartureDisplayOrder = 940;

    extension(StationCall call)
    {
        /// <summary>
        /// The notes to report to the train controller and to ask for permission to run on at this call. See
        /// <see cref="TrainControllerNoteExtensions"/>.
        /// </summary>
        public IEnumerable<ICallNote> TrainControllerNotes
        {
            get
            {
                call = call.ValueOrException(nameof(call));
                if (call.Train?.Timetable is not { } timetable) return [];
                return [.. call.TrainControllerClearances.SelectMany(clearance => NoteOf(clearance, timetable.PhoneNumberOf(clearance.Controller)))];
            }
        }
    }

    private static IEnumerable<ICallNote> NoteOf(TrainControllerClearance clearance, int? phone) =>
        clearance switch
        {
            { Kind: ClearanceKind.Arrival } => [Arrival(new ReportArrivalToTrainControllerNote(phone))],
            { Kind: ClearanceKind.Departure, RunsTo: { } to } => [Departure(new AskTrainControllerForPermissionNote(phone, to))],
            { Kind: ClearanceKind.PassThrough, RunsTo: { } to } => [Departure(new ReportPassingAndAskTrainControllerNote(phone, to))],
            { Kind: ClearanceKind.PassThrough } => [Departure(new ReportPassingToTrainControllerNote(phone))],
            _ => [],
        };

    private static GeneratedNote Arrival(GeneratedNote note) =>
        note with { IsForArrival = true, IsStationNote = false, DisplayOrder = ArrivalDisplayOrder };

    private static GeneratedNote Departure(GeneratedNote note) =>
        note with { IsForDeparture = true, IsStationNote = false, DisplayOrder = DepartureDisplayOrder };
}
