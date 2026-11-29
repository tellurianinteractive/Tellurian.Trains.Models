namespace Tellurian.Trains.Models.Drawings.Components;

/// <summary>The layers of a locality view (EX-8).</summary>
[Flags]
public enum LocalityDrawingLayers
{
    /// <summary>Nothing.</summary>
    None = 0,
    /// <summary>The walls and the floor inside them.</summary>
    Walls = 1 << 0,
    /// <summary>Pillars and fixed furniture.</summary>
    Obstacles = 1 << 1,

    /// <summary>Doors and emergency exits with their keep-free zones.</summary>
    Doors = 1 << 2,

    /// <summary>The areas where modules mustn't stand.</summary>
    NoGoZones = 1 << 3,
    /// <summary>The texts of obstacles, doors and no-go zones.</summary>
    Labels = 1 << 4,
    /// <summary>Every layer.</summary>
    All = Walls | Obstacles | Doors | NoGoZones | Labels,
}
