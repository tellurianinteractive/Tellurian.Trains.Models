namespace Tellurian.Trains.Models.Drawings.Components;

/// <summary>
/// Translates between stored end-view coordinates (rail top and centre line) and the coordinates the user
/// measures in. Only what is shown and typed changes; drawings are always stored relative to rail top.
/// </summary>
public sealed record MeasureFrame(MeasureOrigin Kind, Point Origin)
{
    /// <summary>Rail top and the stored centre line: the stored coordinates.</summary>
    public static MeasureFrame RailTopCentre { get; } = new(MeasureOrigin.RailTopCentre, Point.Origin);

    /// <summary>
    /// The frame of <paramref name="kind"/> for <paramref name="profile"/>. Rail top and centre measures from the middle
    /// of the plate as it is now, so it stays centred when one side of the plate is widened; a profile without a plate
    /// uses the stored coordinates.
    /// </summary>
    public static MeasureFrame For(EndProfile profile, MeasureOrigin kind)
    {
        if (PlateShape.From(profile) is not { } plate) return RailTopCentre;
        if (kind == MeasureOrigin.PlateLowerLeft) return new(kind, new(plate.Left, plate.Bottom));
        var middle = (plate.Left + plate.Right) / 2;
        return Math.Abs(middle) <= Tolerance.Length ? RailTopCentre : new(MeasureOrigin.RailTopCentre, new(middle, 0));
    }

    /// <summary>A stored point in this frame.</summary>
    public Point ToDisplay(Point point) => new(point.X - Origin.X, point.Y - Origin.Y);
    /// <summary>A point in this frame as stored.</summary>
    public Point FromDisplay(Point point) => new(point.X + Origin.X, point.Y + Origin.Y);
    /// <summary>A stored X in this frame.</summary>
    public double ToDisplayX(double x) => x - Origin.X;
    /// <summary>An X in this frame as stored.</summary>
    public double FromDisplayX(double x) => x + Origin.X;
    /// <summary>A stored Y in this frame.</summary>
    public double ToDisplayY(double y) => y - Origin.Y;
    /// <summary>A Y in this frame as stored.</summary>
    public double FromDisplayY(double y) => y + Origin.Y;
}
