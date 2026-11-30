namespace Tellurian.Trains.Models.Drawings;

/// <summary>
/// The stretch of an end view's X axis that an end plate covers, mm: the part of an end profile that is there when the
/// profile is placed on a plate narrower than it, or off its centre. The rest of the profile isn't drawn and doesn't
/// count when two ends are checked for fit.
/// </summary>
/// <param name="From">The left end, as seen from outside.</param>
/// <param name="To">The right end, as seen from outside.</param>
public readonly record struct PlateSpan(double From, double To)
{
    /// <summary>The width of the span; 0 when it is empty.</summary>
    public double Width => Math.Max(0, To - From);

    /// <summary>Whether the span covers nothing.</summary>
    public bool IsEmpty => To - From < Geometry.Tolerance.Length;

    /// <summary>Whether <paramref name="x"/> is within the span.</summary>
    public bool Contains(double x) => x >= From - Geometry.Tolerance.Length && x <= To + Geometry.Tolerance.Length;

    /// <summary>The span mirrored about the centre line (X → −X), as an end profile is when it faces another.</summary>
    public PlateSpan MirroredX() => new(-To, -From);

    /// <summary>The part covered by both this span and <paramref name="other"/>.</summary>
    public PlateSpan Intersect(PlateSpan other) => new(Math.Max(From, other.From), Math.Max(Math.Max(From, other.From), Math.Min(To, other.To)));

    /// <summary>The part covered by both <paramref name="first"/> and <paramref name="second"/>; null when neither limits it.</summary>
    public static PlateSpan? Intersect(PlateSpan? first, PlateSpan? second) =>
        first is { } a ? second is { } b ? a.Intersect(b) : a : second;
}
