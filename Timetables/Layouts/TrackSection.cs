namespace Tellurian.Trains.Models.Timetables;

/// <summary>
/// A piece of track that is free, reserved or occupied as a whole: a track of a location, or one track of the line
/// between two neighbouring locations. Sections are compared by value, so they can be keys of what is known about them.
/// </summary>
public closed record TrackSection;
