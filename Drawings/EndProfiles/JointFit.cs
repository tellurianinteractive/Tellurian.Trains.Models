namespace Tellurian.Trains.Models.Drawings;

/// <summary>How well two module ends fit (spec §3.2), from best to worst.</summary>
public enum JointFit
{
    /// <summary>Tracks, screw holes and landscape match. Green ✓, bolted.</summary>
    Fits,

    /// <summary>Tracks and screw holes match, the landscape doesn't, or isn't known. Yellow !, bolted.</summary>
    FitsWithMismatch,

    /// <summary>Tracks match, as those of two single-track ends always do, screw holes don't, or aren't known. Yellow + clamp symbol, clamped.</summary>
    FitsWithClamps,

    /// <summary>The number of tracks, their distance centre to centre or their gauge differs. Red ✕.</summary>
    Incompatible,
}
