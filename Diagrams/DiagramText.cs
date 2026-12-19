namespace Tellurian.Trains.Models.Diagrams;

/// <summary>A line of text.</summary>
/// <param name="X">The horizontal position of its <paramref name="Anchor"/>.</param>
/// <param name="Y">The vertical position of its baseline.</param>
/// <param name="Text">The text.</param>
/// <param name="Anchor">Which part of the text is at the position.</param>
/// <param name="FontSize">The size.</param>
/// <param name="Color">The colour.</param>
public sealed record DiagramText(double X, double Y, string Text, DiagramTextAnchor Anchor, double FontSize, string Color) : DiagramShape
{
    // No browser measures the text here, so its extent is estimated, as parts of the font size.
    private const double GlyphWidth = 0.62;
    private const double Ascent = 0.8;
    private const double Descent = 0.2;

    /// <summary>The font family, as in CSS; <see langword="null"/> for that of the page.</summary>
    public string? FontFamily { get; init; }

    /// <summary>The weight, as in CSS: 400 is normal and 700 bold.</summary>
    public int FontWeight { get; init; } = 400;

    /// <summary>How many degrees the text is turned clockwise around its position.</summary>
    public double Angle { get; init; }

    /// <summary>The space the text takes, estimated from its length.</summary>
    public override DiagramFrame Bounds
    {
        get
        {
            var width = Text.Length * FontSize * GlyphWidth;
            var left = Anchor switch
            {
                DiagramTextAnchor.Start => 0,
                DiagramTextAnchor.End => -width,
                _ => -width / 2,
            };
            var top = -FontSize * Ascent;
            var bottom = FontSize * Descent;
            return Turned(left, top, left + width, top).Including(Turned(left, bottom, left + width, bottom));
        }
    }

    private DiagramFrame Turned(double x1, double y1, double x2, double y2)
    {
        var (sin, cos) = Math.SinCos(Angle * Math.PI / 180);
        return DiagramFrame.Between(
            X + (x1 * cos) - (y1 * sin), Y + (x1 * sin) + (y1 * cos),
            X + (x2 * cos) - (y2 * sin), Y + (x2 * sin) + (y2 * cos));
    }
}
