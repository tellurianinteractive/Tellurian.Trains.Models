namespace Tellurian.Trains.Models.Timetables;

/// <summary>
/// How the dispatch lists set out a train that both arrives at and departs from a location: on two rows or on one.
/// Station lists and train controllers' lists alike; see <c>train.ClearancesAt</c>.
/// </summary>
public enum DispatchListLayout
{
    /// <summary>
    /// An arrival row and a departure row for every train that arrives and departs, whether it stops or not: clearing
    /// a train in and clearing it onward are two actions, and other trains may fall between them.
    /// </summary>
    TwoRows = 0,

    /// <summary>
    /// One row for a train that arrives and departs, at its departure time and with the arrival time left out.
    /// </summary>
    Compact = 1,
}
