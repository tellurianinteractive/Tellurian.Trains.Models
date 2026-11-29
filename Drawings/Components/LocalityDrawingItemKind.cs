namespace Tellurian.Trains.Models.Drawings.Components;

/// <summary>The kinds of selectable items in a locality drawing.</summary>
public enum LocalityDrawingItemKind
{
    /// <summary>A corner of the walls, where wall <c>i - 1</c> ends and wall <c>i</c> starts.</summary>
    Corner,

    /// <summary>A wall, from corner <c>i</c> to the next corner.</summary>
    Wall,

    /// <summary>A pillar or fixed furniture.</summary>
    Obstacle,

    /// <summary>A door or emergency exit.</summary>
    Door,

    /// <summary>An area where modules mustn't stand.</summary>
    NoGoZone,

    /// <summary>A handle of a selected obstacle: a corner, or the edge of a round pillar (<see cref="LocalityDrawingItem.Part"/>).</summary>
    ObstacleHandle,

    /// <summary>A corner handle of a selected no-go zone.</summary>
    NoGoZoneHandle,

    /// <summary>A handle of a selected door: 0 and 1 the ends of the opening, 2 the far edge of the area kept free.</summary>
    DoorHandle,
}
