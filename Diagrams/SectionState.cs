namespace Tellurian.Trains.Models.Diagrams;

/// <summary>What a section is used for now.</summary>
public enum SectionState
{
    /// <summary>No train uses it.</summary>
    Free = 0,

    /// <summary>It is cleared for a train that has not reached it yet.</summary>
    Reserved = 1,

    /// <summary>A train is on it, or on its way into it.</summary>
    Occupied = 2,
}
