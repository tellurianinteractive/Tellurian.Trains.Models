namespace Tellurian.Trains.Models.Drawings;

/// <summary>
/// The rail system a layout is run with, and which tracks it therefore takes: a two-rail layout takes two-rail tracks,
/// and 2/3-rail tracks (<see cref="EndProfileTrack.IsTwoAndThreeRail"/>) only when it permits them; a three-rail layout
/// takes three-rail tracks, 2/3-rail ones included.
/// </summary>
/// <param name="RailSystem">The rail system of the layout; two-rail unless stated.</param>
/// <param name="PermitsTwoRailCompatibleModules">For a two-rail layout: whether modules with 2/3-rail tracks are permitted.</param>
public sealed record LayoutRails(RailSystem RailSystem = RailSystem.TwoRail, bool PermitsTwoRailCompatibleModules = false)
{
    /// <summary>A two-rail layout that doesn't permit 2/3-rail modules.</summary>
    public static LayoutRails Default { get; } = new();

    /// <summary>Whether the layout takes <paramref name="track"/>.</summary>
    public bool Allows(EndProfileTrack track)
    {
        ArgumentNullException.ThrowIfNull(track);
        return RailSystem switch
        {
            RailSystem.ThreeRail => track.RailSystem == RailSystem.ThreeRail,
            _ => track.RailSystem == RailSystem.TwoRail || (track.IsTwoAndThreeRail && PermitsTwoRailCompatibleModules),
        };
    }

    /// <summary>Whether the layout takes every track of <paramref name="profile"/>.</summary>
    public bool Allows(EndProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        return profile.Tracks.All(Allows);
    }
}
