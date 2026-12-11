namespace Tellurian.Trains.Models.Drawings;

/// <summary>Whether the modules of a layout drawing suit its rail system.</summary>
public static class LayoutDrawingContentExtensionsForRails
{
    extension(LayoutDrawingContent layout)
    {
        /// <summary>
        /// Every exit of the layout's modules wired for rail systems that the layout doesn't take
        /// (<see cref="ModuleExit.EffectiveRailSystems"/>, <see cref="LayoutRails"/>), e.g. a three-rail end in a two-rail
        /// layout, or an end wired for both where they aren't permitted, also when nothing is joined to it. Exits whose rail
        /// systems aren't known are left out.
        /// </summary>
        public IReadOnlyList<RailSystemMismatch> RailSystemMismatches()
        {
            var rails = layout.Rails;
            return [.. layout.Modules.SelectMany(placed => placed.Module.Drawing.Exits
                .Where(exit => exit.EndProfile is not null)
                .Select(exit => (exit, railSystems: exit.EffectiveRailSystems(exit.EndProfileFrom(layout.FindEndProfile))))
                .Where(e => !rails.Allows(e.railSystems))
                .Select(e => new RailSystemMismatch(placed.Id, ExitPlace.Of(placed.Module.Drawing, e.exit)!, e.exit.EndProfile!, e.railSystems)))];
        }
    }
}
