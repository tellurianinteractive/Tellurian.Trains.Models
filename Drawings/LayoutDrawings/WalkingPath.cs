namespace Tellurian.Trains.Models.Drawings;

/// <summary>
/// A path for train drivers to walk along while following their trains (HP-18). It may pass under duck-under areas, but
/// not through other modules (VA-13).
/// </summary>
public sealed class WalkingPath : LayoutPart
{
    /// <summary>The identity of the path, unique among the layout drawing's walking paths; given by <see cref="LayoutDrawing.Add(WalkingPath)"/>.</summary>
    public int Id { get; set; }

    /// <summary>An open path in locality coordinates, mm; for a path that belongs to a module, worked out from where it stands (<see cref="Attachment"/>).</summary>
    public required PathDrawing CentreLine { get; set; }

    /// <summary>The module the path belongs to, so that it follows it; null for a path drawn freely.</summary>
    public WalkingPathAttachment? Attachment { get; set; }

    /// <summary>The width, mm; null uses <see cref="LayoutDrawingSettings.WalkingPathWidth"/>.</summary>
    public double? Width { get; set; }

    /// <summary>A label shown in the drawing.</summary>
    public string? Label { get; set; }

    /// <summary>The width of the path, its own or that of <paramref name="settings"/>, mm.</summary>
    public double EffectiveWidth(LayoutDrawingSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return Width ?? settings.WalkingPathWidth;
    }

    /// <inheritdoc/>
    public override WalkingPath Copy() => (WalkingPath)base.Copy();

    /// <inheritdoc/>
    public override string ToString() => Label ?? Id.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
