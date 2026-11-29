namespace Tellurian.Trains.Models.Drawings;

/// <summary>The kinds of locality elements that dimensions can refer to (HP-21).</summary>
public enum LocalityElementKind
{
    /// <summary>A wall, by its index in the locality's outline.</summary>
    Wall,

    /// <summary>An obstacle, by its id in the locality.</summary>
    Obstacle,
}
