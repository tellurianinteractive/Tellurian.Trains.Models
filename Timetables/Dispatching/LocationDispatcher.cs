namespace Tellurian.Trains.Models.Timetables;

/// <summary>
/// Who clears the trains at a location (<c>timetable.DispatcherOf(location)</c>): the dispatcher of a station, or a
/// train controller. Holds nothing where nobody does. A switch over it is checked to be complete.
/// </summary>
public union LocationDispatcher(Station, TrainController);
