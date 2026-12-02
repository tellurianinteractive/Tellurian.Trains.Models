namespace Tellurian.Trains.Models.Drawings;

/// <summary>
/// The rail system a layout is run with, and which module ends it therefore takes (decision 22 of
/// <c>CrossAppReview.md</c>): a two-rail layout takes two-rail ends, and ends wired for both two- and three-rail only when
/// it permits them; a three-rail layout takes every end wired for three-rail, those wired for both included.
/// </summary>
/// <param name="RailSystem">The rail system of the layout; two-rail unless stated.</param>
/// <param name="PermitsTwoRailCompatibleModules">For a two-rail layout: whether module ends wired for both are permitted.</param>
public sealed record LayoutRails(RailSystem RailSystem = RailSystem.TwoRail, bool PermitsTwoRailCompatibleModules = false)
{
    /// <summary>A two-rail layout that doesn't permit ends wired for both.</summary>
    public static LayoutRails Default { get; } = new();

    /// <summary>
    /// Whether the layout takes a module end wired for <paramref name="railSystems"/>
    /// (<see cref="ModuleExit.EffectiveRailSystems"/>). An end whose rail systems aren't known is taken.
    /// </summary>
    public bool Allows(IReadOnlyCollection<RailSystem> railSystems)
    {
        ArgumentNullException.ThrowIfNull(railSystems);
        if (railSystems.Count == 0) return true;
        return RailSystem switch
        {
            RailSystem.ThreeRail => railSystems.Contains(RailSystem.ThreeRail),
            _ => railSystems.Contains(RailSystem.TwoRail) && (PermitsTwoRailCompatibleModules || !railSystems.Contains(RailSystem.ThreeRail)),
        };
    }

    /// <summary>
    /// Whether module ends wired for <paramref name="first"/> and <paramref name="second"/> can be joined as far as their
    /// rail systems go: they share one. Ends whose rail systems aren't known can be joined to any.
    /// </summary>
    public static bool CanJoin(IReadOnlyCollection<RailSystem> first, IReadOnlyCollection<RailSystem> second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        return first.Count == 0 || second.Count == 0 || first.Intersect(second).Any();
    }
}
