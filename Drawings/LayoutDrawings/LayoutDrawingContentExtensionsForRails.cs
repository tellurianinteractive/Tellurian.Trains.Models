namespace Tellurian.Trains.Models.Drawings;

/// <summary>Whether the modules of a layout drawing suit its rail system.</summary>
public static class LayoutDrawingContentExtensionsForRails
{
    extension(LayoutDrawingContent layout)
    {
        /// <summary>
        /// Every exit of the layout's modules whose end profile has a track that the layout doesn't take, e.g. a three-rail
        /// track in a two-rail layout, or a 2/3-rail track where they aren't permitted, also when nothing is joined to it.
        /// Exits whose end profile isn't in the layout are left out.
        /// </summary>
        public IReadOnlyList<RailSystemMismatch> RailSystemMismatches()
        {
            var rails = layout.Rails;
            return [.. layout.Modules.SelectMany(placed => placed.Module.Drawing.Exits
                .Where(exit => layout.FindEndProfile(exit.EndProfile.Id) is { } profile && !rails.Allows(profile))
                .Select(exit => new RailSystemMismatch(placed.Id, ExitPlace.Of(placed.Module.Drawing, exit)!, exit.EndProfile)))];
        }
    }
}
