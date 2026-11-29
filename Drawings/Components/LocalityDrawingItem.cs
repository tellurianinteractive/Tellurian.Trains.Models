namespace Tellurian.Trains.Models.Drawings.Components;

/// <summary>
/// An item of a locality drawing by its kind and index in the locality's list of that kind; for a handle, <see cref="Part"/>
/// tells which of its item's handles it is. Indexes refer to the current document; a selection is cleared when items
/// are added or removed.
/// </summary>
public readonly record struct LocalityDrawingItem(LocalityDrawingItemKind Kind, int Index, int Part = 0)
{
    /// <summary>Corner <paramref name="index"/> of the walls.</summary>
    public static LocalityDrawingItem Corner(int index) => new(LocalityDrawingItemKind.Corner, index);
    /// <summary>Wall <paramref name="index"/>.</summary>
    public static LocalityDrawingItem Wall(int index) => new(LocalityDrawingItemKind.Wall, index);
    /// <summary>Obstacle <paramref name="index"/>.</summary>
    public static LocalityDrawingItem Obstacle(int index) => new(LocalityDrawingItemKind.Obstacle, index);
    /// <summary>Door <paramref name="index"/>.</summary>
    public static LocalityDrawingItem Door(int index) => new(LocalityDrawingItemKind.Door, index);
    /// <summary>No-go zone <paramref name="index"/>.</summary>
    public static LocalityDrawingItem NoGoZone(int index) => new(LocalityDrawingItemKind.NoGoZone, index);
    /// <summary>Handle <paramref name="part"/> of obstacle <paramref name="index"/>.</summary>
    public static LocalityDrawingItem ObstacleHandle(int index, int part) => new(LocalityDrawingItemKind.ObstacleHandle, index, part);
    /// <summary>Handle <paramref name="part"/> of no-go zone <paramref name="index"/>.</summary>
    public static LocalityDrawingItem NoGoZoneHandle(int index, int part) => new(LocalityDrawingItemKind.NoGoZoneHandle, index, part);
    /// <summary>Handle <paramref name="part"/> of door <paramref name="index"/>.</summary>
    public static LocalityDrawingItem DoorHandle(int index, int part) => new(LocalityDrawingItemKind.DoorHandle, index, part);

    /// <summary>True for a handle that resizes its item.</summary>
    public bool IsHandle => Kind is LocalityDrawingItemKind.ObstacleHandle or LocalityDrawingItemKind.NoGoZoneHandle or LocalityDrawingItemKind.DoorHandle;

    /// <summary>The item a handle belongs to; the item itself for anything else.</summary>
    public LocalityDrawingItem Owner => Kind switch
    {
        LocalityDrawingItemKind.ObstacleHandle => Obstacle(Index),
        LocalityDrawingItemKind.NoGoZoneHandle => NoGoZone(Index),
        LocalityDrawingItemKind.DoorHandle => Door(Index),
        _ => this,
    };

    /// <summary>The kind, index and, for a handle, its part, e.g. <c>Door:2</c>, as <see cref="TryParse"/> reads it.</summary>
    public override string ToString() => IsHandle ? $"{Kind}:{Index}:{Part}" : $"{Kind}:{Index}";

    /// <summary>Reads <see cref="ToString"/>'s text back, e.g. from a stored editor state.</summary>
    public static bool TryParse(string? text, out LocalityDrawingItem item)
    {
        item = default;
        var parts = text?.Split(':');
        if (parts is not { Length: 2 or 3 } || !Enum.TryParse<LocalityDrawingItemKind>(parts[0], out var kind) || !int.TryParse(parts[1], out var index)) return false;
        var part = 0;
        if (parts.Length == 3 && !int.TryParse(parts[2], out part)) return false;
        item = new(kind, index, part);
        return true;
    }
}
