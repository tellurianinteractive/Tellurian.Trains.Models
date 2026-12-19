using Tellurian.Trains.Models.Timetables;

namespace Tellurian.Trains.Models.Diagrams;

/// <summary>What is shown on top of a topology as it is now: the states of its sections, and the trains.</summary>
public sealed record DiagramContent
{
    /// <summary>Nothing but the topology.</summary>
    public static DiagramContent Empty { get; } = new();

    /// <summary>The sections that are not free.</summary>
    public IReadOnlyDictionary<TrackSection, SectionState> States { get; init; } = new Dictionary<TrackSection, SectionState>();

    /// <summary>The trains, each on the section where it is.</summary>
    public IReadOnlyList<DiagramTrain> Trains { get; init; } = [];

    /// <summary>The state of a section: free when nothing else is known.</summary>
    /// <param name="section">The section.</param>
    public SectionState StateOf(TrackSection section) => States.GetValueOrDefault(section, SectionState.Free);
}
