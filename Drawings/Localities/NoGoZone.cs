namespace Tellurian.Trains.Models.Drawings;

/// <summary>An area of a locality where nothing may be placed, e.g. in front of a fire hose cabinet.</summary>
public sealed class NoGoZone : LayoutPart
{
    /// <summary>The identity of the zone, unique among the locality's no-go zones; given by <see cref="LocalityDrawing.Add(NoGoZone)"/>.</summary>
    public int Id { get; set; }

    /// <summary>A closed path in locality coordinates, mm.</summary>
    public required PathDrawing Area { get; set; }

    /// <summary>Why nothing may be placed there.</summary>
    public required string Reason { get; set; }

    /// <inheritdoc/>
    public override NoGoZone Copy() => (NoGoZone)base.Copy();

    /// <inheritdoc/>
    public override string ToString() => Reason;
}
