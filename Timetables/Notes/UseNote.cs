namespace Tellurian.Trains.Models.Timetables;

/// <summary>Note saying which <see cref="ScheduledObject"/> to use.</summary>
public sealed record UseNote(ScheduledObject ScheduledObject) : GeneratedNote;
