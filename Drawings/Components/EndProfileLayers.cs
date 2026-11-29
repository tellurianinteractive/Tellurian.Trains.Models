namespace Tellurian.Trains.Models.Drawings.Components;

/// <summary>The layers of an end profile view (EX-8).</summary>
[Flags]
public enum EndProfileLayers
{
    /// <summary>Nothing.</summary>
    None = 0,
    /// <summary>The outline of the plate.</summary>
    Outline = 1 << 0,
    /// <summary>The ground line.</summary>
    GroundLine = 1 << 1,
    /// <summary>The tracks in cross-section.</summary>
    Tracks = 1 << 2,
    /// <summary>The screw holes.</summary>
    ScrewHoles = 1 << 3,
    /// <summary>The dowels.</summary>
    Dowels = 1 << 4,

    /// <summary>The rail-top reference line (RÖK), always shown in the editor (EP-2).</summary>
    RailTop = 1 << 5,

    /// <summary>The texts: track labels and the rail-top text.</summary>
    Labels = 1 << 6,
    /// <summary>Every layer.</summary>
    All = Outline | GroundLine | Tracks | ScrewHoles | Dowels | RailTop | Labels,
}
