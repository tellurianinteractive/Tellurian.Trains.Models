namespace Tellurian.Trains.Models.Drawings.Components;

/// <summary>
/// Where a door's opening, symbols and label are drawn in a locality: the module entrance arrow and the emergency exit sign
/// in the area in front of the door, and the label beyond it. Shared by the locality view and the locality editor.
/// </summary>
public static class DoorSymbols
{
    /// <summary>The ends of a door's opening, on the wall.</summary>
    public static (Point Start, Point End) Opening(Door door)
    {
        var half = door.Position.Left * (door.Width / 2);
        return (door.Position.Position + half, door.Position.Position - half);
    }

    /// <summary>
    /// The symbol of a module entrance (HA-7): a double arrow, in and out, from the door into the locality, as a closed
    /// outline. It takes most of its place in front of the door (<see cref="SymbolCells"/>).
    /// </summary>
    public static IReadOnlyList<Point> EntranceSymbol(Door door)
    {
        var cell = SymbolCells(door)[^1];
        var length = SymbolShare * Math.Min(cell.Width, cell.Depth);
        var forward = door.Position.Forward;
        var left = door.Position.Left;
        var start = cell.Center - forward * (length / 2);
        var end = start + forward * length;
        double head = length * 0.3, headHalf = length * 0.2, shaftHalf = length * 0.06;
        Point At(Point from, double along, double side) => from + forward * along + left * side;
        return
        [
            start, At(start, head, headHalf), At(start, head, shaftHalf), At(end, -head, shaftHalf), At(end, -head, headHalf),
            end, At(end, -head, -headHalf), At(end, -head, -shaftHalf), At(start, head, -shaftHalf), At(start, head, -headHalf),
        ];
    }

    /// <summary>
    /// Where the emergency exit sign of <paramref name="door"/> is drawn: a square in its place in front of the exit
    /// (<see cref="SymbolCells"/>), turned so that the running figure runs towards the exit. Where that would turn the
    /// sign upside down, it is <c>Mirrored</c> instead, running the other way in its own frame, as the left-hand
    /// drawing of the sign does.
    /// </summary>
    public static (Point Center, double Size, Angle Rotation, bool Mirrored) EmergencySign(Door door)
    {
        var cell = SymbolCells(door)[0];
        var towardsExit = door.Position.Heading + Angle.Half;
        // The sign's up direction is its running direction turned a quarter left; it mustn't point down on screen.
        var mirrored = Math.Cos(towardsExit.Radians) < -Tolerance.Collinear;
        return (cell.Center, SymbolShare * Math.Min(cell.Width, cell.Depth), (mirrored ? towardsExit + Angle.Half : towardsExit).Normalized, mirrored);
    }

    /// <summary>
    /// Where a door's <paramref name="label"/> is centred: just beyond the area kept free in front of the door, so it
    /// doesn't cover the door's symbols. The text is upright, so on a wall at the side it reaches into the locality with
    /// half its width, and in a wall above or below with half its height. <paramref name="textSize"/> is its height, mm.
    /// </summary>
    public static Point LabelPosition(Door door, string label, double textSize)
    {
        var forward = door.Position.Forward;
        var halfWidth = label.Length * EndProfileLabel.CharacterWidth * textSize / 2;
        var halfHeight = textSize / 2;
        var reach = Math.Abs(forward.X) * halfWidth + Math.Abs(forward.Y) * halfHeight;
        return door.Position.Advanced(FreeDepth(door) + LabelGap * textSize + reach).Position;
    }

    /// <summary>The gap between the area in front of a door and its label, as a share of the text height.</summary>
    private const double LabelGap = 0.4;

    /// <summary>How much of its place in front of a door a symbol takes.</summary>
    private const double SymbolShare = 0.8;

    /// <summary>The depth in front of a door that symbols are drawn in: its keep-free depth, or its width without one.</summary>
    private static double FreeDepth(Door door) => door.KeepFreeDepth > 0 ? door.KeepFreeDepth : door.Width;

    /// <summary>
    /// The places of a door's symbols in the area in front of it, the emergency exit sign first: the whole area for
    /// one symbol; for an emergency exit that is also a module entrance, two halves, side by side along the wall or
    /// stacked into the locality (the sign nearest the door), whichever lets the symbols be larger.
    /// </summary>
    private static IReadOnlyList<SymbolCell> SymbolCells(Door door)
    {
        var depth = FreeDepth(door);
        var forward = door.Position.Forward;
        var middle = door.Position.Position + forward * (depth / 2);
        if (door.Kind != DoorKind.EmergencyExit || !door.IsModuleEntrance) return [new(middle, door.Width, depth)];
        var sideBySide = Math.Min(door.Width / 2, depth);
        var stacked = Math.Min(door.Width, depth / 2);
        if (stacked > sideBySide)
            return [new(middle - forward * (depth / 4), door.Width, depth / 2), new(middle + forward * (depth / 4), door.Width, depth / 2)];
        var left = door.Position.Left * (door.Width / 4);
        return [new(middle + left, door.Width / 2, depth), new(middle - left, door.Width / 2, depth)];
    }

    /// <summary>A place for a symbol in front of a door: its centre, its width along the wall and its depth into the locality.</summary>
    private readonly record struct SymbolCell(Point Center, double Width, double Depth);
}
