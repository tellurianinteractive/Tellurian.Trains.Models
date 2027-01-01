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

    /// <summary>
    /// The length, mm, of the longest way through the module along its drawn tracks: of the shortest routes between each two of its
    /// end plates, the longest one. With one end plate, as at a terminus, it is to the track end farthest away. Null when no tracks join
    /// two end plates.
    /// </summary>
    public static double? LongestLength(ModuleDrawing drawing, Func<Guid, EndProfile?> endProfiles)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        ArgumentNullException.ThrowIfNull(endProfiles);
        if (drawing.TrackElements.Count == 0) return null;
        var graph = new ModuleTrackGraph(drawing);
        var ends = ModuleGeometry.AvailablePlates(drawing, endProfiles)
            .Select(p => ModuleRouteEnd.Plate(new ModuleEndPlate { Pose = p.Pose, Width = p.Width }))
            .ToList();
        return ends.Count == 1
            ? graph.FarthestFrom(ends[0])
            : ends.SelectMany((from, i) => ends.Skip(i + 1).Select(to => graph.Route(from, to)?.Length)).Max();
    }

    /// <summary>
    /// The length, mm, along the tracks from the end plate of the exit at <paramref name="place"/>: the shortest route to
    /// another end plate, or, where no other can be reached, as at a terminus, to the track end farthest away. Null when
    /// the exit isn't on a drawn end plate or no track starts there.
    /// </summary>
    public static double? LengthFrom(ModuleDrawing drawing, ExitPlace place)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        ArgumentNullException.ThrowIfNull(place);
        if (place.In(drawing)?.PlateId is not int plateId || drawing.EndPlate(plateId) is not { } plate) return null;
        var graph = new ModuleTrackGraph(drawing);
        var from = ModuleRouteEnd.Plate(plate);
        return drawing.EndPlates
            .Where(other => other.Id != plateId)
            .Select(other => graph.Route(from, ModuleRouteEnd.Plate(other))?.Length)
            .Min() ?? graph.FarthestFrom(from);
    }
}
