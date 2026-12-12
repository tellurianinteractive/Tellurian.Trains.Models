namespace Tellurian.Trains.Models.Drawings;

/// <summary>What is wrong with a locality drawing; UIs show a text per code.</summary>
public enum LocalityDrawingProblemCode
{
    /// <summary>A wall starts and ends at the same point: two corners of the locality are in the same place.</summary>
    WallWithoutLength,

    /// <summary>A side of a pillar or fixed furniture starts and ends at the same point.</summary>
    ObstacleSideWithoutLength,

    /// <summary>A side of a no-go zone starts and ends at the same point.</summary>
    NoGoZoneSideWithoutLength,
}

/// <summary>
/// A problem of a locality drawing: side <paramref name="Side"/> of the item with index <paramref name="Item"/> in
/// <see cref="LocalityDrawing.Obstacles"/> or <see cref="LocalityDrawing.NoGoZones"/>. For a wall, <paramref name="Side"/>
/// is the wall and <paramref name="Item"/> is 0.
/// </summary>
public sealed record LocalityDrawingProblem(LocalityDrawingProblemCode Code, int Item, int Side);

/// <summary>Checks a locality drawing for what can be drawn and saved, but should be put right.</summary>
public static class LocalityDrawingValidation
{
    /// <summary>Validates <paramref name="locality"/>.</summary>
    /// <returns>The problems found; empty when there are none.</returns>
    public static IReadOnlyList<LocalityDrawingProblem> Validate(LocalityDrawing locality)
    {
        ArgumentNullException.ThrowIfNull(locality);
        return
        [
            .. WithoutLength(LocalityDrawingProblemCode.WallWithoutLength, [locality.Outline]),
            .. WithoutLength(LocalityDrawingProblemCode.ObstacleSideWithoutLength, locality.Obstacles.Select(o => o.Area)),
            .. WithoutLength(LocalityDrawingProblemCode.NoGoZoneSideWithoutLength, locality.NoGoZones.Select(z => z.Area)),
        ];
    }

    private static IEnumerable<LocalityDrawingProblem> WithoutLength(LocalityDrawingProblemCode code, IEnumerable<PathDrawing> areas) =>
        areas.SelectMany((area, item) => area.StepsWithoutLength().Select(side => new LocalityDrawingProblem(code, item, side)));
}
