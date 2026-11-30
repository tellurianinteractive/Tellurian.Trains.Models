namespace Tellurian.Trains.Models.Drawings;

/// <summary>What a hole in an end plate is for.</summary>
public enum ScrewHoleKind
{
    /// <summary>A hole for a bolt that joins two module ends; the default.</summary>
    JointBolt,

    /// <summary>A hole for a guide pin that aligns two module ends.</summary>
    GuidePin,
}
