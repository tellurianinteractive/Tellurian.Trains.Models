namespace Tellurian.Trains.Models.Drawings;

/// <summary>How a joint of a layout drawing is marked (HP-11, <see cref="JointCheck.Marker"/>), with the colour apps draw it in.</summary>
public enum JointMarker
{
    /// <summary>Neither the end profiles nor the tracks can be compared, e.g. an end profile isn't available. Grey.</summary>
    Unknown,

    /// <summary>The end profiles fit (<see cref="JointFit.Fits"/>). Green ✓.</summary>
    Fits,

    /// <summary>The end profiles fit, the ground line doesn't (<see cref="JointFit.FitsWithMismatch"/>). Yellow !.</summary>
    FitsWithMismatch,

    /// <summary>The end profiles fit with clamps (<see cref="JointFit.FitsWithClamps"/>). Yellow with a clamp symbol.</summary>
    FitsWithClamps,

    /// <summary>The end profiles don't fit (<see cref="JointFit.Incompatible"/>). Red ✕.</summary>
    Incompatible,

    /// <summary>
    /// An end has no end profile, and the tracks line up (<see cref="TrackAlignment"/>). Purple: checked by the tracks
    /// only, so screw holes and ground line are not known to fit.
    /// </summary>
    TracksAligned,

    /// <summary>An end has no end profile, and the tracks don't line up (<see cref="TrackAlignment"/>). Red ✕, as incompatible.</summary>
    TracksNotAligned,
}
