
namespace Tellurian.Trains.Models.Drawings;

/// <summary>
/// What follows from a <see cref="ModuleDrawing"/>, worked out the same way wherever it is asked: in Module Draw, in the
/// Module Registry and when a layout drawing is read (<c>ModelSurfaceAnalysis.md</c> 4.2.1). Once the drawing can tell a
/// feature, the feature is no longer entered.
/// </summary>
public static class ModuleDrawings
{
    extension(ModuleDrawing drawing)
    {
        /// <summary>The drawing has duck-under areas: the operator passes under the module (MD-19).</summary>
        public bool HasDuckUnder => drawing.DuckUnderAreas.Count > 0;

        /// <summary>The line ends on the module: the drawing has one exit.</summary>
        public bool IsEndOfLine => drawing.Kind == ModuleKind.EndOfLine;

        /// <summary>
        /// The gauges of the module's track, in millimetres, each once and smallest first: those of the tracks of its
        /// exits' end profiles, which <paramref name="endProfiles"/> finds by id, and those its drawn tracks state
        /// (<see cref="TrackElement.Gauges"/>). An end profile it can't find adds nothing.
        /// </summary>
        public IReadOnlyList<double> Gauges(Func<Guid, EndProfile?> endProfiles) =>
            [.. ExitTracks(drawing, endProfiles).SelectMany(track => track.Gauges)
                .Concat(drawing.TrackElements.SelectMany(t => t.Gauges ?? []))
                .Distinct().Order()];

        /// <summary>
        /// The rail systems the module is wired for, each once and two-rail first: those of its exits
        /// (<see cref="ModuleExit.EffectiveRailSystems"/>), whose end profiles <paramref name="endProfiles"/> finds by id
        /// for exits that don't state them. Empty when no exit tells.
        /// </summary>
        public IReadOnlyList<RailSystem> RailSystems(Func<Guid, EndProfile?> endProfiles)
        {
            ArgumentNullException.ThrowIfNull(endProfiles);
            return [.. drawing.Exits.SelectMany(exit => exit.EffectiveRailSystems(exit.EndProfileFrom(endProfiles))).Distinct().Order()];
        }
    }

    private static IEnumerable<EndProfileTrack> ExitTracks(ModuleDrawing drawing, Func<Guid, EndProfile?> endProfiles)
    {
        ArgumentNullException.ThrowIfNull(endProfiles);
        return drawing.Exits.Select(exit => exit.EndProfileFrom(endProfiles)).OfType<EndProfile>().SelectMany(profile => profile.Tracks);
    }
}
