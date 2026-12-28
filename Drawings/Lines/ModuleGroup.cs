namespace Tellurian.Trains.Models.Drawings;

/// <summary>
/// Modules that follow each other in one <see cref="Line"/> and belong together, under a name, e.g. the modules of a station
/// (HP-25). An editor moves them and turns them around as one piece. It doesn't change where the modules stand, so that a
/// reader can leave it out. Not the same as a connected group, which is everything that is joined together.
/// </summary>
public sealed class ModuleGroup : LayoutPart
{
    /// <summary>The identity of the group, unique among the groups of the layout; given by <c>layout.Add(group)</c>.</summary>
    public int Id { get; set; }

    /// <summary>What the group is called.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>The ids of its modules in the layout (<see cref="PlacedModule.Id"/>), in the order of their line. A module is in one group at most.</summary>
    public List<int> ModuleIds { get; set; } = [];

    /// <summary>A copy with a list of its own.</summary>
    public override ModuleGroup Copy()
    {
        var copy = (ModuleGroup)base.Copy();
        copy.ModuleIds = [.. ModuleIds];
        return copy;
    }

    /// <inheritdoc/>
    public override string ToString() => Name;
}
