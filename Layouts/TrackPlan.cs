namespace Tellurian.Trains.Models.Layouts;

/// <summary>
/// How the tracks of a location are joined, as its drawing has them: which ways trains can and cannot run between its
/// tracks and the lines it is on. It is made when a layout drawing is read; a location entered by hand has none.
/// </summary>
public sealed class TrackPlan
{
    /// <summary>The <see cref="OperationLocation.Id"/> of the location.</summary>
    public int LocationId { get; set; }

    /// <summary>The points where tracks join or end.</summary>
    public IList<TrackPlanNode> Nodes { get; set; } = [];

    /// <summary>The track between them.</summary>
    public IList<TrackPlanSegment> Segments { get; set; } = [];

    /// <summary>Which segments a train can run between where they meet.</summary>
    public IList<TrackPassage> Passages { get; set; } = [];

    /// <summary>Where tracks leave the location.</summary>
    public IList<TrackPlanExit> Exits { get; set; } = [];

    /// <summary>A copy that can be changed without changing this.</summary>
    public TrackPlan Copy() => new()
    {
        LocationId = LocationId,
        Nodes = [.. Nodes],
        Segments = [.. Segments],
        Passages = [.. Passages],
        Exits = [.. Exits],
    };
}
