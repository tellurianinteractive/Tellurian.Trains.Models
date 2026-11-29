namespace Tellurian.Trains.Models.Timetables;

/// <summary>Note saying to move the <see cref="ScheduledObject"/> to parking.</summary>
public sealed record ToParkingNote(ScheduledObject ScheduledObject) : GeneratedNote;
