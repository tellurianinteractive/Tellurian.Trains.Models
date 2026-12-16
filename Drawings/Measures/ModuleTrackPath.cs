using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Models.Drawings;

/// <summary>
/// The path a module is measured along (MD-10, ModuleDrawing §5.4): its main path, or, when it has none, the shortest
/// route along its drawn tracks from one of its two end plates to the other (<see cref="ModuleTrackGraph"/>). A module
/// that hasn't two end plates, or whose tracks don't join them, has none.
/// </summary>
public static class ModuleTrackPath
{
    /// <summary>The main path, or else the shortest track route between the two end plates; null when there is neither.</summary>
    public static SegmentPath? Of(ModuleDrawing drawing)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        return drawing.MainPath?.ToPath() ?? AlongTracks(drawing);
    }

    /// <summary>The shortest track route from the first end plate to the second; null without two end plates or such a route.</summary>
    public static SegmentPath? AlongTracks(ModuleDrawing drawing)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        if (drawing.EndPlates.Count != 2 || drawing.TrackElements.Count == 0) return null;
        return new ModuleTrackGraph(drawing).Route(ModuleRouteEnd.Plate(drawing.EndPlates[0]), ModuleRouteEnd.Plate(drawing.EndPlates[1]))?.Path;
    }
}
