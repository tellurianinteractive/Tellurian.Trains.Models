namespace Tellurian.Trains.Models.Timetables;

/// <summary>
/// Which side of its circle a location's signature is printed on. Over the circle is the house style and
/// is used wherever it is clear; the other three are what keep a signature off the track, and the side
/// ones are the only answer where track runs both up and down from the same location.
/// </summary>
public enum TopologyLabelSide
{
    /// <summary>Over the circle — the house style, used wherever no track runs through it.</summary>
    Above,

    /// <summary>Under the circle.</summary>
    Below,

    /// <summary>To the right of the circle, reading away from it.</summary>
    Right,

    /// <summary>To the left of the circle, reading towards it.</summary>
    Left,
}
