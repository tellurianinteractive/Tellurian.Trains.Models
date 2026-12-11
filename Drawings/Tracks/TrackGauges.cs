namespace Tellurian.Trains.Models.Drawings;

/// <summary>
/// The usual gauges of a scale, after NEM 010 (and NMRA for 0 at 1:48), for choosing a track's gauges
/// (<see cref="TrackElement.Gauges"/>), and the gauges a track has.
/// </summary>
public static class TrackGauges
{
    /// <summary>A gauge of a scale, e.g. H0m at 12 mm.</summary>
    /// <param name="Name">What it is called, e.g. "H0m".</param>
    /// <param name="Millimetres">The distance between the rails, mm.</param>
    public sealed record Gauge(string Name, double Millimetres);

    /// <summary>
    /// The usual gauges of <paramref name="scale"/>, standard gauge first, then narrower gauges, widest first; none for a
    /// scale that isn't in the suite's list (<c>Scale.Known</c>).
    /// </summary>
    public static IReadOnlyList<Gauge> Of(Scale? scale) => Scale.Known(scale)?.Id switch
    {
        1 => [new("N", 9), new("Nm", 6.5), new("Ne", 4.5)],
        2 => [new("TT", 12), new("TTm", 9), new("TTe", 6.5)],
        3 => [new("H0", 16.5), new("H0m", 12), new("H0e", 9), new("H0i", 6.5)],
        4 => [new("00", 16.5), new("009", 9)],
        5 => [new("0", 32), new("0m", 22.5), new("0e", 16.5), new("0i", 12)],
        6 => [new("I", 45), new("Im", 32), new("Ie", 22.5)],
        101 => [new("O", 31.75), new("On3", 19.05), new("On30", 16.5)],
        _ => [],
    };

    /// <summary>The standard gauge of <paramref name="scale"/>, mm; null for a scale that isn't in the suite's list.</summary>
    public static double? Standard(Scale? scale) => Of(scale) is [var first, ..] ? first.Millimetres : null;

    /// <summary>
    /// The gauges of <paramref name="track"/> on a module of <paramref name="scale"/>, mm, smallest first: those it states;
    /// else for a track only marked as narrow gauge (<see cref="TrackElement.IsNarrowGauge"/>, as files written before
    /// gauges were), the scale's first narrow gauge; else none, for the module's standard gauge.
    /// </summary>
    public static IReadOnlyList<double> EffectiveGauges(TrackElement track, Scale? scale)
    {
        ArgumentNullException.ThrowIfNull(track);
        if (track.Gauges is { Count: > 0 } stated) return [.. stated.Distinct().Order()];
        return track.IsNarrowGauge && Of(scale) is [_, var narrow, ..] ? [narrow.Millimetres] : [];
    }

    /// <summary>
    /// Whether <paramref name="track"/> is narrow gauge only: marked so, or with all its gauges narrower than the standard
    /// gauge of <paramref name="scale"/>. Drawn in a lighter tint (MD-21).
    /// </summary>
    public static bool IsNarrow(TrackElement track, Scale? scale)
    {
        ArgumentNullException.ThrowIfNull(track);
        if (track.Gauges is not { Count: > 0 } gauges) return track.IsNarrowGauge;
        return Standard(scale) is { } standard && gauges.TrueForAll(g => g < standard - Geometry.Tolerance.Length);
    }

    /// <summary>Whether <paramref name="track"/> has more than one gauge: a mixed-gauge track, e.g. standard and narrow gauge on three rails.</summary>
    public static bool IsMixed(TrackElement track)
    {
        ArgumentNullException.ThrowIfNull(track);
        return track.Gauges is { } gauges && gauges.Distinct().Count() > 1;
    }
}
