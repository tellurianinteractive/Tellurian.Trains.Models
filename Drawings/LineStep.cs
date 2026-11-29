using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Models.Drawings;

/// <summary>A straight step to <see cref="End"/>.</summary>
public sealed record LineStep(Point End) : PathStep
{
    /// <inheritdoc/>
    public override Segment ToSegment(Point start) => new LineSegment(start, End);
}
