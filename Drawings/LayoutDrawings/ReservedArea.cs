namespace Tellurian.Trains.Models.Drawings;

/// <summary>
/// An area of the locality reserved for something else at the meeting, e.g. another layout, where the modules shouldn't
/// stand. Unlike a no-go zone of the locality (<see cref="NoGoZone"/>), it is for one meeting only.
/// </summary>
public sealed class ReservedArea : LayoutPart
{
    /// <summary>The identity of the area, unique among the layout drawing's reserved areas; given by <see cref="LayoutDrawing.Add(ReservedArea)"/>.</summary>
    public int Id { get; set; }

    /// <summary>A closed path in locality coordinates, mm.</summary>
    public required PathDrawing Area { get; set; }

    /// <summary>What it is reserved for, shown in the drawing.</summary>
    public string? Label { get; set; }

    /// <summary>A note for the reader.</summary>
    public string? Note { get; set; }

    /// <inheritdoc/>
    public override ReservedArea Copy() => (ReservedArea)base.Copy();

    /// <inheritdoc/>
    public override string ToString() => Label ?? Id.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
