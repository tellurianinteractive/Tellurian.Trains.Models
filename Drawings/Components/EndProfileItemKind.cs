namespace Tellurian.Trains.Models.Drawings.Components;

/// <summary>The kinds of selectable items in an end profile drawing.</summary>
public enum EndProfileItemKind
{
    /// <summary>A track.</summary>
    Track,
    /// <summary>A screw hole.</summary>
    ScrewHole,
    /// <summary>A dowel.</summary>
    Dowel,
    /// <summary>The outline of the plate.</summary>
    Outline,
    /// <summary>The ground line.</summary>
    GroundLine,

    /// <summary>A point of the plate's upper edge.</summary>
    PlatePoint,
}
