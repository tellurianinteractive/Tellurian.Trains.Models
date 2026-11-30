using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Models.Drawings;

/// <summary>
/// An end plate as it lies in the drawing (ModuleDrawing §4.2), with the exits on it. The corners are named as seen
/// standing outside the module looking at the plate, matching the end view.
/// </summary>
/// <param name="Id">The plate's id (<see cref="ModuleEndPlate.Id"/>); null for the plate of an exit that isn't on a drawn
/// plate, which is centred on the exit and as wide as its end profile, as in files written before plates were drawn.</param>
/// <param name="Pose">The centre of the plate on its joint face, heading out of the module.</param>
/// <param name="Width">The width of the plate, mm.</param>
/// <param name="Exits">The exits on the plate, in the order of the drawing; none before an end profile is given to it.</param>
public sealed record EndPlate(int? Id, Pose Pose, double Width, IReadOnlyList<ModuleExit> Exits)
{
    /// <summary>The corner on the left as seen from outside.</summary>
    public Point LeftCorner => Pose.Position - Pose.Left * (Width / 2);

    /// <summary>The corner on the right as seen from outside.</summary>
    public Point RightCorner => Pose.Position + Pose.Left * (Width / 2);

    /// <summary>The first exit on the plate; null when it has none.</summary>
    public ModuleExit? Exit => Exits.Count > 0 ? Exits[0] : null;

    /// <summary>Whether the plate is a part of the drawing (<see cref="ModuleDrawing.EndPlates"/>).</summary>
    public bool IsDrawn => Id is not null;

    /// <summary>
    /// The part of the end profile at <paramref name="exit"/> that lies on the plate, in the end view X of the profile as
    /// built at the exit (its orientation).
    /// </summary>
    public PlateSpan SpanAt(ModuleExit exit)
    {
        ArgumentNullException.ThrowIfNull(exit);
        var left = (LeftCorner - exit.Pose.Position).Dot(exit.Pose.Left);
        var right = (RightCorner - exit.Pose.Position).Dot(exit.Pose.Left);
        return new(Math.Min(left, right), Math.Max(left, right));
    }
}
