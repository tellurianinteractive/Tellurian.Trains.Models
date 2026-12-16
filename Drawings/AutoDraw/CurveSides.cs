namespace Tellurian.Trains.Models.Drawings;

/// <summary>The shape of the long sides of a curved module between its end plates.</summary>
public enum CurveSides
{
    /// <summary>The sides follow the curve: arcs concentric with the track.</summary>
    Curved,
    /// <summary>
    /// Each curve of a side is one straight line from where it starts to where it ends, e.g. from end-plate corner to
    /// end-plate corner, which makes a curved module a trapezoid.
    /// </summary>
    Straight,
}
