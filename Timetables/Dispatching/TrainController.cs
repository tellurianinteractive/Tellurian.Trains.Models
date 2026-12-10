namespace Tellurian.Trains.Models.Timetables;

/// <summary>
/// A train controller (German <em>Zugleiter</em>): one person who works the trains on a line of unstaffed locations,
/// typically a branch line, by telephone. The loco driver reports arrival to the controller and asks for permission
/// to run on to the next location. Planner data for one meeting, kept in <see cref="Timetable.TrainControllers"/>; a
/// location is worked by one through <see cref="LocationPlanning.TrainControllerId"/>.
/// </summary>
/// <remarks>
/// References are kept as ids, as everything the planner decides for a location is, so a change to the layout never
/// leaves a stale object behind. Read them through <c>timetable.StationOf(controller)</c>,
/// <c>timetable.LocationsWorkedBy(controller)</c> and <c>timetable.TrainControllerOf(location)</c>.
/// </remarks>
public sealed class TrainController : IEquatable<TrainController>
{
    /// <summary>The identity of the train controller within the timetable.</summary>
    public int Id { get; set; }

    /// <summary>What the controller is called, e.g. "Zugleiter Nebenbahn".</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// The phone number the controller is reached on: a short extension of the meeting's telephone system, kept as a
    /// number like <see cref="LocationPlanning.PhoneNumber"/>. Optional; where it is missing, a controller sitting at
    /// a station is reached on the station's number (<c>timetable.PhoneNumberOf(controller)</c>).
    /// </summary>
    public int? PhoneNumber { get; set; }

    /// <summary>
    /// The <see cref="OperationLocation.Id"/> of the manned station the controller sits at, or <c>null</c> for a desk
    /// of its own. In force only while that location is a manned station (<c>timetable.StationOf(controller)</c>);
    /// kept either way, so unmanning the station and manning it again does not lose it.
    /// </summary>
    public int? StationId { get; set; }

    /// <inheritdoc/>
    public bool Equals(TrainController? other) => other is not null && Id == other.Id;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is TrainController other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => Id.GetHashCode();

    /// <inheritdoc/>
    public override string ToString() => Name;
}
