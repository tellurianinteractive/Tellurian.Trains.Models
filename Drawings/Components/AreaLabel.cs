using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Models.Drawings.Components;

/// <summary>
/// The text of an area, such as a no-go zone or a reserved area, written as large as fits inside it: along the longer side of a
/// rectangle, otherwise across the middle of the area, but never smaller than the drawing's other texts.
/// </summary>
/// <param name="Center">The centre of the text.</param>
/// <param name="Size">The text height, mm.</param>
/// <param name="Rotation">The direction the text is written in.</param>
public readonly record struct AreaLabel(Point Center, double Size, Angle Rotation)
{
    /// <summary>The width of a character relative to the text height, a little more than the average, so that a text rather fits.</summary>
    public const double CharacterWidth = 0.62;

    /// <summary>The part of the area's height that the text may take.</summary>
    public const double HeightShare = 0.5;

    /// <summary>The part of the area's length that the text may take.</summary>
    public const double LengthShare = 0.85;

    /// <summary>Where and how large <paramref name="text"/> is written in <paramref name="area"/>, at least <paramref name="leastSize"/> high.</summary>
    public static AreaLabel Fit(PathDrawing area, string text, double leastSize)
    {
        ArgumentNullException.ThrowIfNull(area);
        ArgumentNullException.ThrowIfNull(text);
        double length, height;
        Point center;
        var rotation = Angle.Zero;
        if (area.TryGetRectangle(out var rectangleCenter, out var width, out var depth, out var turn))
        {
            center = rectangleCenter;
            (length, height, rotation) = width >= depth ? (width, depth, turn) : (depth, width, turn + Angle.Quarter);
        }
        else
        {
            // An area of another shape: the text across its middle, in the part of its bounding box that is surely inside a round or bevelled area.
            var bounds = area.Tessellate(Tolerance.AreaChord).Bounds;
            center = bounds.Center;
            (length, height) = (bounds.Width * 0.7, bounds.Height * 0.7);
        }
        var characters = Math.Max(1, text.Length);
        var size = Math.Min(height * HeightShare, length * LengthShare / (characters * CharacterWidth));
        return new(center, Math.Max(size, leastSize), rotation.Signed);
    }
}
