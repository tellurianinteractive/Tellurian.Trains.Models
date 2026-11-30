namespace Tellurian.Trains.Models.Drawings;

/// <summary>What differs between two drawings of the same end profile.</summary>
[Flags]
public enum EndProfileChanges
{
    /// <summary>Nothing differs.</summary>
    None = 0,
    /// <summary>The designation or the short name.</summary>
    Designation = 1 << 0,
    /// <summary>The scale.</summary>
    Scale = 1 << 1,
    /// <summary>The standards the profile belongs to.</summary>
    Standards = 1 << 2,
    /// <summary>The tracks.</summary>
    Tracks = 1 << 3,
    /// <summary>The screw holes: where they are, their sizes and kinds, and which are optional.</summary>
    ScrewHoles = 1 << 4,
    /// <summary>The outline of the plate.</summary>
    Outline = 1 << 6,
    /// <summary>The ground line.</summary>
    GroundLine = 1 << 7,

    /// <summary>The source document or the Registry id.</summary>
    Source = 1 << 8,
}
