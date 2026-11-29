using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Models.Drawings;

/// <summary>
/// How far the end of a line is from the exit it should join, a loop or a rejoining line closing (VA-5): the
/// <see cref="Line.EndAt"/> joint, with both modules placed.
/// </summary>
/// <param name="First">The last module's exit, where the line ends.</param>
/// <param name="Second">The exit it should join.</param>
/// <param name="Gap">The misfit, in the frame of <paramref name="First"/>.</param>
/// <param name="IsWithin">Whether the gap is within the layout drawing's <see cref="LayoutDrawingSettings.JointGap"/> and <see cref="LayoutDrawingSettings.JointAngle"/>.</param>
public sealed record ClosureCheck(ExitReference First, ExitReference Second, ClosureGap Gap, bool IsWithin);
