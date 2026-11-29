using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Models.Drawings;

/// <summary>Where a module of a layout drawing stands in the locality, worked out from its group's anchor along the lines (HP-5).</summary>
/// <param name="ModuleId">The <see cref="PlacedModule.Id"/>.</param>
/// <param name="Placement">From the module's coordinates to the locality's: rotated and moved, never mirrored.</param>
public sealed record ModulePlacement(int ModuleId, Transform Placement)
{
    /// <summary>The module's local origin and X axis in locality coordinates.</summary>
    public Pose Pose => Placement.Apply(Pose.Origin);

    /// <summary><paramref name="point"/> of the module, in locality coordinates.</summary>
    public Point ToLocality(Point point) => Placement.Apply(point);

    /// <summary><paramref name="pose"/> of the module, such as an exit, in locality coordinates.</summary>
    public Pose ToLocality(Pose pose) => Placement.Apply(pose);
}
