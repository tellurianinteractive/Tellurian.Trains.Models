namespace Tellurian.Trains.Models.Drawings.Components;

/// <summary>
/// An item of an end profile drawing: a track, screw hole or dowel by its index, or the outline or ground line.
/// Indexes refer to the current document; a selection is cleared when items are added or removed.
/// </summary>
public readonly record struct EndProfileItem(EndProfileItemKind Kind, int Index = 0)
{
    /// <summary>The outline of the plate.</summary>
    public static EndProfileItem Outline => new(EndProfileItemKind.Outline);
    /// <summary>The ground line.</summary>
    public static EndProfileItem GroundLine => new(EndProfileItemKind.GroundLine);
    /// <summary>Track <paramref name="index"/>.</summary>
    public static EndProfileItem Track(int index) => new(EndProfileItemKind.Track, index);
    /// <summary>Screw hole <paramref name="index"/>.</summary>
    public static EndProfileItem ScrewHole(int index) => new(EndProfileItemKind.ScrewHole, index);
    /// <summary>Dowel <paramref name="index"/>.</summary>
    public static EndProfileItem Dowel(int index) => new(EndProfileItemKind.Dowel, index);
    /// <summary>Point <paramref name="index"/> of the plate's upper edge.</summary>
    public static EndProfileItem PlatePoint(int index) => new(EndProfileItemKind.PlatePoint, index);

    /// <summary>The kind and index, e.g. <c>Track:1</c>, as <see cref="TryParse"/> reads it.</summary>
    public override string ToString() => $"{Kind}:{Index}";

    /// <summary>Reads <see cref="ToString"/>'s text back, e.g. from a stored editor state.</summary>
    public static bool TryParse(string? text, out EndProfileItem item)
    {
        item = default;
        var parts = text?.Split(':');
        if (parts is not { Length: 2 } || !Enum.TryParse<EndProfileItemKind>(parts[0], out var kind) || !int.TryParse(parts[1], out var index)) return false;
        item = new(kind, index);
        return true;
    }
}
