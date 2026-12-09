namespace Tellurian.Trains.Models.Timetables;

/// <summary>
/// The train has pulled in on a lockable siding where nobody is on duty: the driver sets the switches
/// back to the main track once it stands there.
/// </summary>
public sealed record RestoreSwitchesAfterArrivalNote : GeneratedNote;

/// <summary>
/// The train has pulled out of a lockable siding where nobody is on duty: the driver sets the switches
/// back to the main track once it has left.
/// </summary>
public sealed record RestoreSwitchesAfterDepartureNote : GeneratedNote;

/// <summary>
/// Derives the notes telling the driver to set the switches back to the main track at a lockable siding
/// of an unmanned location.
/// </summary>
/// <remarks>
/// At a manned station somebody on duty works the switches; anywhere else the driver who turned them
/// into the siding has to turn them back, so that the line is clear again. The notes are the driver's
/// alone: there is nobody at the location to read them on a station list.
/// </remarks>
public static class RestoreSwitchesNoteExtensions
{
    /// <summary>
    /// Where the arrival note sits: right after the notes saying whether there is work here at all, since
    /// the switches are set back as soon as the train stands clear of them, before any work begins.
    /// </summary>
    private const int ArrivalDisplayOrder = 160;

    /// <summary>
    /// Where the departure note sits: last, since setting the switches back is the last thing done here.
    /// </summary>
    private const int DepartureDisplayOrder = 950;

    extension(StationCall call)
    {
        /// <summary>
        /// The notes to set the switches back to the main track: one on arrival where the train arrives
        /// here, one on departure where it leaves from here — provided it stops on a lockable track
        /// (<see cref="StationTrack.IsLockable"/>) of a location that is not a manned station and has at
        /// least one main track (<see cref="StationTrack.IsMain"/>).
        /// </summary>
        /// <remarks>
        /// A train starting here has not come in through the switches, and one ending here does not go
        /// out through them, so the first call of a run gets no arrival note and the last no departure
        /// note. A train that passes through is not on the siding at all. The train itself need not run
        /// on the main track here; it is enough that the location has one for the switches to lie for.
        /// </remarks>
        public IEnumerable<ICallNote> RestoreSwitchesNotes
        {
            get
            {
                call = call.ValueOrException(nameof(call));
                if (call.Train is not { } train || !call.IsStop || !call.Track.IsLockable) return [];
                var location = call.OperationLocation;
                if (location is Station { IsManned: true }) return [];
                // Without a main track there is nothing to set the switches back to.
                if (!location.Tracks.Any(track => track.IsMain)) return [];

                // By reference: a train can hold two calls that compare equal, and only identity says
                // which of them this one is.
                var calls = train.CallsInRunOrder;
                var index = -1;
                for (var i = 0; i < calls.Count; i++)
                    if (ReferenceEquals(calls[i], call)) { index = i; break; }
                if (index < 0) return [];

                List<ICallNote> notes = [];
                if (index > 0)
                    notes.Add(new RestoreSwitchesAfterArrivalNote { IsForArrival = true, IsStationNote = false, DisplayOrder = ArrivalDisplayOrder });
                if (index < calls.Count - 1)
                    notes.Add(new RestoreSwitchesAfterDepartureNote { IsForDeparture = true, IsStationNote = false, DisplayOrder = DepartureDisplayOrder });
                return notes;
            }
        }
    }
}
