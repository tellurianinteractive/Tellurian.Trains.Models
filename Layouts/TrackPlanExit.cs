namespace Tellurian.Trains.Models.Layouts;

/// <summary>Where a track of a <see cref="TrackPlan"/> leaves the location.</summary>
/// <param name="NodeId">The <see cref="TrackPlanNode.Id"/> of the point where it leaves.</param>
/// <param name="Side">The side of the location it leaves from.</param>
public sealed record TrackPlanExit(int NodeId, ExitSide Side)
{
    /// <summary>
    /// The <see cref="OperationLocation.Id"/> of the neighbouring location the line leads to; <see langword="null"/> when it
    /// leads to none.
    /// </summary>
    public int? NeighbourId { get; init; }

    /// <summary>
    /// Which track of the line it is, counted from 1 on the left as seen by a train leaving the location. Counted this
    /// way it stays right when the stretch is turned round.
    /// </summary>
    public int TrackFromLeft { get; init; } = 1;
}
