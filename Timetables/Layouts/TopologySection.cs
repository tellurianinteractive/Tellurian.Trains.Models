namespace Tellurian.Trains.Models.Timetables;

/// <summary>
/// The track between two neighbouring operation locations — one track stretch of the layout — drawn as a
/// straight line between where the two are, at whatever angle that turns out to be.
/// </summary>
/// <param name="FromX">The horizontal position of the location at one end.</param>
/// <param name="FromY">The vertical position of the location at one end.</param>
/// <param name="ToX">The horizontal position of the location at the other end.</param>
/// <param name="ToY">The vertical position of the location at the other end.</param>
/// <param name="Tracks">
/// How many parallel tracks the stretch has. A double track is drawn as two lines either side of the
/// centre, which is why track several timetable stretches run over may not be: see <paramref name="Colors"/>.
/// </param>
/// <param name="Colors">
/// The colours of the timetable stretches running over this track stretch, in stretch order. The first is
/// the colour the track itself is drawn in; the renderer lays the rest over it as dashes rather than as
/// further parallel lines, which would read as extra tracks. Empty where no timetable stretch runs over
/// the stretch at all, which the renderer draws in a neutral grey so the gap can be seen.
/// </param>
public sealed record TopologySection(
    double FromX, double FromY, double ToX, double ToY, int Tracks, IReadOnlyList<string> Colors)
{
    /// <summary>The <see cref="OperationLocation.Id"/> of the location at the end (<see cref="FromX"/>, <see cref="FromY"/>).</summary>
    public int FromLocationId { get; init; }

    /// <summary>The <see cref="OperationLocation.Id"/> of the location at the end (<see cref="ToX"/>, <see cref="ToY"/>).</summary>
    public int ToLocationId { get; init; }

    /// <summary>
    /// The ids of the timetable stretches running over this track stretch, in the order of <see cref="Colors"/>, so
    /// that a drawing can show some of the timetable stretches only.
    /// </summary>
    public IReadOnlyList<int> TimetableStretchIds { get; init; } = [];

    /// <summary>Whether no timetable stretch runs over this piece of track.</summary>
    public bool IsUncovered => Colors.Count == 0;
}
