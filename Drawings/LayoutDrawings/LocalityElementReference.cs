using System.Text.Json.Serialization;

namespace Tellurian.Trains.Models.Drawings;

/// <summary>A wall (by index) or an obstacle (by id) of the layout drawing's locality, as a reference for dimensions (HP-21).</summary>
public sealed record LocalityElementReference : ExtensibleRecord
{
    /// <summary>What is referred to.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public required LocalityElementKind Kind { get; init; }

    /// <summary>For <see cref="LocalityElementKind.Wall"/>: the index of the wall in the locality outline.</summary>
    public int? WallIndex { get; init; }

    /// <summary>For <see cref="LocalityElementKind.Obstacle"/>: the obstacle's <see cref="Obstacle.Id"/>.</summary>
    public int? ObstacleId { get; init; }

    /// <summary>The wall with <paramref name="index"/>.</summary>
    public static LocalityElementReference Wall(int index) => new() { Kind = LocalityElementKind.Wall, WallIndex = index };

    /// <summary>The obstacle with <paramref name="id"/>.</summary>
    public static LocalityElementReference Obstacle(int id) => new() { Kind = LocalityElementKind.Obstacle, ObstacleId = id };
}
