namespace Tellurian.Trains.Models.Drawings;

/// <summary>
/// The module a walking path belongs to (HP-18): along one of its sides, outside the spaces for its operators, or through one
/// of its duck-under areas, across the track. The path's <see cref="WalkingPath.CentreLine"/> is worked out from the module
/// where it stands and stored, so that a reader needn't work it out; it follows the module when the layout is changed.
/// </summary>
public sealed record WalkingPathAttachment : ExtensibleRecord
{
    /// <summary>The placed module (<see cref="PlacedModule.Id"/>).</summary>
    public required int ModuleId { get; init; }

    /// <summary>The side of the module drawing the path runs along (index into <see cref="ModuleDrawing.Sides"/>); null when it goes through a duck-under area.</summary>
    public int? SideIndex { get; init; }

    /// <summary>The duck-under area the path goes through (index into <see cref="ModuleDrawing.DuckUnderAreas"/>); null when it runs along a side.</summary>
    public int? DuckUnderIndex { get; init; }

    /// <summary>A path along <paramref name="sideIndex"/> of the module <paramref name="moduleId"/>.</summary>
    public static WalkingPathAttachment AlongSide(int moduleId, int sideIndex) => new() { ModuleId = moduleId, SideIndex = sideIndex };

    /// <summary>A path through duck-under area <paramref name="duckUnderIndex"/> of the module <paramref name="moduleId"/>.</summary>
    public static WalkingPathAttachment ThroughDuckUnder(int moduleId, int duckUnderIndex) => new() { ModuleId = moduleId, DuckUnderIndex = duckUnderIndex };
}
