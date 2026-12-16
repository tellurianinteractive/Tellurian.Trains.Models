using static Tellurian.Trains.Models.Drawings.ModuleExtensions;

namespace Tellurian.Trains.Models.Drawings;

/// <summary>
/// The module's name written on its surface (MD-23): its name, e.g. <c>Tellby</c>, with its designation, e.g.
/// <c>SFjä 7900</c>, in smaller text under it when it has a prefix and a number, and else the names of its owners: a
/// prefix already says who owns the module (decided 2026-12-16; until then the designation was the title). It runs along the track, centred between the track ends,
/// and is placed on the side of the track that is above it as the text is read on screen. So when a module is turned
/// on screen, e.g. placed in a layout drawing, the text still reads upright and stays above the track.
/// The text is as big as fits between the tracks and the module's side and within the module's length, up to a
/// maximum, so that it can be read in a layout drawing without zooming in much.
/// </summary>
public static class ModuleNameLabel
{
    /// <summary>The largest title height, mm.</summary>
    public const double MaxTitleSize = 150;

    /// <summary>The smallest title height, mm; used also when even that doesn't fit.</summary>
    public const double MinTitleSize = 15;

    /// <summary>The height of the line under the title relative to the title.</summary>
    public const double SubtitlePerTitleSize = 0.6;

    /// <summary>The space between the tracks, the text and the module's side, and between the lines, relative to the title size.</summary>
    public const double MarginPerTitleSize = 0.25;

    /// <summary>The width of an average character relative to the text height, to estimate how wide a text is.</summary>
    public const double CharacterWidthPerSize = 0.6;

    /// <summary>How much of the track length the text may take up.</summary>
    public const double LengthShare = 0.9;

    private const int FitIterations = 4;

    /// <summary>How much smaller to try text that reaches beyond the outline, each step.</summary>
    private const double ShrinkStep = 0.9;

    /// <summary>
    /// The lines to write, or null when the module has neither a designation nor a name. With a prefix and a number: the
    /// name, with the designation under it, or the designation alone when there is no name. Otherwise: the module's
    /// title (its name, with the number when it has one), with the owners under it.
    /// </summary>
    public static ModuleNameText? Text(Module module)
    {
        ArgumentNullException.ThrowIfNull(module);
        // The prefix in the designation already says who owns the module.
        if (module.Designation is { } designation && !string.IsNullOrWhiteSpace(module.Prefix))
            return string.IsNullOrWhiteSpace(module.Name) ? new(designation, null) : new(module.Name.Trim(), designation);
        var title = module.Title;
        if (title.Length == 0) return null;
        var owners = string.IsNullOrWhiteSpace(module.ModuleOwners) ? null : module.ModuleOwners.Trim();
        return new(title, owners);
    }

    /// <summary>
    /// Where and how big to write <paramref name="text"/> on <paramref name="drawing"/>, in module coordinates: as big as
    /// fits between the tracks and the side, within the module's length and inside its outline, at least
    /// <see cref="MinTitleSize"/>. <see cref="ModuleNamePlacement.IsInside"/> tells whether it is within the outline.
    /// </summary>
    /// <param name="drawing">The module's drawing.</param>
    /// <param name="text">The name, and the line under it when written.</param>
    /// <param name="screenRotation">How much the module is turned on screen, counter-clockwise; zero in a module view.</param>
    /// <param name="trackHalfWidth">Half the width of a track, e.g. half the sleeper length, mm.</param>
    /// <param name="maxTitleSize">The largest title height, mm.</param>
    public static ModuleNamePlacement Place(ModuleDrawing drawing, ModuleNameText text, Angle screenRotation, double trackHalfWidth, double maxTitleSize = MaxTitleSize)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        ArgumentNullException.ThrowIfNull(text);
        var (middle, length) = Middle(drawing);
        var rotation = UprightOnScreen(middle.Heading + screenRotation) - screenRotation;
        var up = Vector.FromAngle(rotation).LeftNormal;
        var side = up.Dot(middle.Left) >= 0 ? 1.0 : -1.0;
        var hasSubtitle = text.Subtitle is not null;
        var lines = 1 + (hasSubtitle ? MarginPerTitleSize + SubtitlePerTitleSize : 0);
        var charactersPerSize = Math.Max(text.Title.Length, hasSubtitle ? text.Subtitle!.Length * SubtitlePerTitleSize : 0) * CharacterWidthPerSize;
        var room = SideDistance(drawing, middle, side);
        var largest = Math.Max(maxTitleSize, MinTitleSize);

        var size = largest;
        var edge = 0.0;
        for (var i = 0; i < FitIterations; i++)
        {
            edge = FreeDistance(drawing, middle, side, size * charactersPerSize / 2, trackHalfWidth, size * (lines + 2 * MarginPerTitleSize));
            var fitsAcross = (room - edge) / (lines + 2 * MarginPerTitleSize);
            var fitsAlong = length > 0 && charactersPerSize > 0 ? LengthShare * length / charactersPerSize : double.PositiveInfinity;
            var fitted = Math.Clamp(Math.Min(fitsAcross, fitsAlong), MinTitleSize, largest);
            if (Math.Abs(fitted - size) < Tolerance.Length) break;
            size = fitted;
        }

        // On a curve or an irregular module, text as long as the track can still reach beyond the sides: make it smaller.
        var outline = Outline(drawing);
        var placement = At(size, edge);
        while (!IsWithin(placement) && size > MinTitleSize)
        {
            size = Math.Max(MinTitleSize, size * ShrinkStep);
            edge = FreeDistance(drawing, middle, side, size * charactersPerSize / 2, trackHalfWidth, size * (lines + 2 * MarginPerTitleSize));
            placement = At(size, edge);
        }
        return placement with { IsInside = IsWithin(placement) };

        ModuleNamePlacement At(double titleSize, double fromTrack)
        {
            var subtitleSize = titleSize * SubtitlePerTitleSize;
            var bottom = fromTrack + titleSize * MarginPerTitleSize;
            var subtitle = hasSubtitle ? middle.Position + up * (bottom + subtitleSize / 2) : (Point?)null;
            var title = middle.Position + up * (bottom + titleSize * lines - titleSize / 2);
            return new(title, subtitle, rotation, titleSize, hasSubtitle ? subtitleSize : null);
        }

        bool IsWithin(ModuleNamePlacement at) =>
            outline is not null && TextBox(at.Title, text.Title, at.TitleSize, rotation).All(outline.Contains) &&
            (at.Subtitle is not { } under || TextBox(under, text.Subtitle!, at.SubtitleSize!.Value, rotation).All(outline.Contains));
    }

    /// <summary>The corners of a line of text centred at <paramref name="centre"/>, as wide as its characters are estimated to be.</summary>
    public static IReadOnlyList<Point> TextBox(Point centre, string text, double size, Angle rotation)
    {
        ArgumentNullException.ThrowIfNull(text);
        var along = Vector.FromAngle(rotation) * (text.Length * CharacterWidthPerSize * size / 2);
        var across = Vector.FromAngle(rotation).LeftNormal * (size / 2);
        return [centre - along - across, centre + along - across, centre + along + across, centre - along + across];
    }

    /// <summary>The outline of the drawing as a closed polyline: its sides, joined by its end plates; null without sides.</summary>
    private static Polyline? Outline(ModuleDrawing drawing)
    {
        if (drawing.Sides.Count == 0) return null;
        var points = drawing.Sides.SelectMany(s => s.Path.ToPath().Tessellate().Points).ToList();
        return points.Count < 3 ? null : new Polyline(points, isClosed: true);
    }

    /// <summary>
    /// Where to write a note of one line, e.g. a curved module's radius and angle, so that it doesn't cover the name: on the
    /// other side of the track, in the same direction as the name, centred along the track in the first gap between the
    /// tracks that holds it.
    /// </summary>
    /// <param name="drawing">The module's drawing.</param>
    /// <param name="screenRotation">How much the module is turned on screen, counter-clockwise; zero in a module view.</param>
    /// <param name="trackHalfWidth">Half the width of a track, e.g. half the sleeper length, mm.</param>
    /// <param name="size">The text height, mm.</param>
    /// <param name="length">The text width, mm.</param>
    public static ModuleNotePlacement PlaceUnder(ModuleDrawing drawing, Angle screenRotation, double trackHalfWidth, double size, double length)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        var (middle, _) = Middle(drawing);
        var rotation = UprightOnScreen(middle.Heading + screenRotation) - screenRotation;
        var up = Vector.FromAngle(rotation).LeftNormal;
        var side = up.Dot(middle.Left) >= 0 ? -1.0 : 1.0;
        var margin = size * MarginPerTitleSize;
        var edge = FreeDistance(drawing, middle, side, length / 2, trackHalfWidth, size + 2 * margin);
        return new(middle.Position - up * (edge + margin + size / 2), rotation);
    }

    /// <summary>
    /// The middle of the path the module is measured along (<see cref="ModuleTrackPath"/>), or of the longest track when
    /// there is none, and the length of that path.
    /// </summary>
    private static (Pose Middle, double Length) Middle(ModuleDrawing drawing)
    {
        var path = ModuleTrackPath.Of(drawing)
            ?? drawing.TrackElements.SelectMany(t => t.Routes()).OrderByDescending(r => r.Length).FirstOrDefault();
        if (path is not null) return (path.PoseAt(path.Length / 2), path.Length);
        var exit = drawing.Exits.Count > 0 ? drawing.Exits[0].Pose : Pose.Origin;
        return (exit.Reversed(), 0);
    }

    /// <summary>The direction turned half a turn if needed, so that it is in (-90°, 90°] on screen and the text reads upright.</summary>
    private static Angle UprightOnScreen(Angle heading)
    {
        var degrees = heading.Signed.Degrees;
        return new(degrees > Angle.Quarter.Degrees ? degrees - Angle.Half.Degrees : degrees <= -Angle.Quarter.Degrees ? degrees + Angle.Half.Degrees : degrees);
    }

    /// <summary>The distance from the middle, on <paramref name="side"/> of the track, to the nearest side of the module; infinite without sides.</summary>
    private static double SideDistance(ModuleDrawing drawing, Pose middle, double side)
    {
        var nearest = double.PositiveInfinity;
        foreach (var path in drawing.Sides.Select(s => s.Path.ToPath()))
        {
            var points = path.Tessellate().Points;
            for (var i = 1; i < points.Count; i++)
            {
                if (Across(points[i - 1], points[i], middle, side, 0) is { } range && range.Min > 0) nearest = Math.Min(nearest, range.Min);
            }
        }
        return nearest;
    }

    /// <summary>
    /// The distance from the middle, on <paramref name="side"/> of the track, to the first gap between tracks that is
    /// <paramref name="needed"/> wide, looking only at the tracks within <paramref name="halfWidth"/> along the track.
    /// </summary>
    private static double FreeDistance(ModuleDrawing drawing, Pose middle, double side, double halfWidth, double trackHalfWidth, double needed)
    {
        var occupied = new List<(double From, double To)>();
        foreach (var route in drawing.TrackElements.SelectMany(t => t.Routes()))
        {
            var points = route.Tessellate().Points;
            for (var i = 1; i < points.Count; i++)
            {
                if (Across(points[i - 1], points[i], middle, side, halfWidth) is { } range)
                    occupied.Add((range.Min - trackHalfWidth, range.Max + trackHalfWidth));
            }
        }
        var edge = 0.0;
        foreach (var (from, to) in occupied.Where(o => o.To > 0).OrderBy(o => o.From))
        {
            if (from - edge >= needed) break;
            edge = Math.Max(edge, to);
        }
        return edge;
    }

    /// <summary>The lateral range, on <paramref name="side"/>, of the part of the edge within <paramref name="halfWidth"/> along the track.</summary>
    private static (double Min, double Max)? Across(Point start, Point end, Pose middle, double side, double halfWidth)
    {
        var forward = middle.Forward;
        var left = middle.Left * side;
        var (a0, l0) = ((start - middle.Position).Dot(forward), (start - middle.Position).Dot(left));
        var (a1, l1) = ((end - middle.Position).Dot(forward), (end - middle.Position).Dot(left));
        if (Math.Max(a0, a1) < -halfWidth || Math.Min(a0, a1) > halfWidth) return null;
        if (Math.Abs(a1 - a0) < Tolerance.Length) return (Math.Min(l0, l1), Math.Max(l0, l1));
        double At(double a) => l0 + (l1 - l0) * (Math.Clamp(a, Math.Min(a0, a1), Math.Max(a0, a1)) - a0) / (a1 - a0);
        var (from, to) = (At(-halfWidth), At(halfWidth));
        return (Math.Min(from, to), Math.Max(from, to));
    }
}

/// <summary>
/// The lines of a module's name label: the name (or the designation when there is no name), and the smaller line under
/// it, the designation or the names of the owners; null when there is none.
/// </summary>
public sealed record ModuleNameText(string Title, string? Subtitle);

/// <summary>
/// Where and how big a module's name label is, in module coordinates: the centres of the title and of the
/// line under it, the direction the text reads in, the text heights in mm, and whether it is inside the module's outline;
/// a module without sides has no outline to be inside.
/// </summary>
public readonly record struct ModuleNamePlacement(Point Title, Point? Subtitle, Angle Rotation, double TitleSize, double? SubtitleSize, bool IsInside = false);

/// <summary>Where a note under a module's track goes (<see cref="ModuleNameLabel.PlaceUnder"/>): its centre and the direction it reads in, in module coordinates.</summary>
public readonly record struct ModuleNotePlacement(Point At, Angle Rotation);
