namespace Tellurian.Trains.Models.Drawings;

/// <summary>What a door in a locality is used for.</summary>
public enum DoorKind
{
    /// <summary>An ordinary door.</summary>
    Door,

    /// <summary>An emergency exit, which must be kept free.</summary>
    EmergencyExit,
}
