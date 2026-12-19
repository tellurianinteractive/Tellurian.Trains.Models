using Tellurian.Trains.Models.Timetables;

namespace Tellurian.Trains.Models.Diagrams;

/// <summary>A train in a diagram.</summary>
/// <param name="Number">The train number as it is to be shown.</param>
/// <param name="Section">The section the train is on.</param>
public sealed record DiagramTrain(string Number, TrackSection Section)
{
    /// <summary>
    /// The <see cref="Layouts.OperationLocation.Id"/> of the neighbouring location the train is on its way to;
    /// <see langword="null"/> when it goes no further.
    /// </summary>
    public int? TowardsLocationId { get; init; }

    /// <summary>
    /// The <see cref="Layouts.OperationLocation.Id"/> of the neighbouring location the train comes from;
    /// <see langword="null"/> when it starts here, or when it is not known.
    /// </summary>
    public int? ComesFromLocationId { get; init; }

    /// <summary>How many whole minutes the train is late; negative when it is early.</summary>
    public int DelayMinutes { get; init; }
}
