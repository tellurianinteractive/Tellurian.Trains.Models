namespace Tellurian.Trains.Models.Layouts;

/// <summary>The side trains keep to on double track.</summary>
public enum TrafficSide
{
    /// <summary>Not known. Counts as <see cref="RightHand"/> where a side is needed.</summary>
    NotGiven = 0,

    /// <summary>Trains run on the left track, seen in their direction of travel.</summary>
    LeftHand = 1,

    /// <summary>Trains run on the right track, seen in their direction of travel.</summary>
    RightHand = 2,
}
