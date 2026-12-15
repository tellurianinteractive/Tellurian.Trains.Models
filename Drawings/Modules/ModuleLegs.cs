namespace Tellurian.Trains.Models.Drawings;

/// <summary>
/// How many legs a module stands on, and whether that is enough: a module with fewer than
/// <see cref="ToStandOnItsOwn"/> is held up by the modules it is joined to, and two joined to each other with fewer than
/// <see cref="ToHoldUpANeighbour"/> each can't stand. The number is the owner's
/// (<see cref="ModuleDrawing.NumberOfLegs"/>) or, when it isn't given, estimated (<see cref="Estimate"/>).
/// </summary>
public static class ModuleLegs
{
    /// <summary>The least number of legs a module stands on its own on.</summary>
    public const int ToStandOnItsOwn = 3;

    /// <summary>The least number of legs with which a module holds up a module joined to it that has fewer.</summary>
    public const int ToHoldUpANeighbour = 2;

    /// <summary>The number of legs a module is assumed to have when nothing else tells.</summary>
    public const int Usual = 4;

    /// <summary>A module shorter than this, mm, is assumed to have no legs.</summary>
    public const double ShortLength = 500;

    /// <summary>The number of legs of <paramref name="module"/>: its owner's, else <see cref="Estimate"/>.</summary>
    public static int Of(Module module)
    {
        ArgumentNullException.ThrowIfNull(module);
        return module.Drawing.NumberOfLegs ?? Estimate(module);
    }

    /// <summary>Whether the number of legs of <paramref name="module"/> is estimated, as its owner hasn't given it.</summary>
    public static bool IsEstimated(Module module)
    {
        ArgumentNullException.ThrowIfNull(module);
        return module.Drawing.NumberOfLegs is null;
    }

    /// <summary>
    /// The number of legs <paramref name="module"/> is assumed to have: none for a duck-under; <see cref="Usual"/> for an
    /// operation location, such as a station; none for a module shorter than <see cref="ShortLength"/>; else <see cref="Usual"/>.
    /// </summary>
    public static int Estimate(Module module)
    {
        ArgumentNullException.ThrowIfNull(module);
        if (module.IsDuckunder) return 0;
        if (module.OperationLocation is not null) return Usual;
        return Length(module.Drawing) < ShortLength ? 0 : Usual;
    }

    /// <summary>Whether <paramref name="module"/> stands on its own legs, without the modules joined to it.</summary>
    public static bool StandsOnItsOwn(Module module) => Of(module) >= ToStandOnItsOwn;

    /// <summary>
    /// Whether two modules joined to each other have too few legs to stand: each fewer than <see cref="ToHoldUpANeighbour"/>.
    /// A module without legs joined to one with two stands; two with one leg each don't.
    /// </summary>
    public static bool TooFewTogether(Module first, Module second) =>
        Of(first) < ToHoldUpANeighbour && Of(second) < ToHoldUpANeighbour;

    /// <summary>
    /// The length of the module, mm: of its main path, else the distance between its exits when it has two; null when
    /// neither tells.
    /// </summary>
    private static double? Length(ModuleDrawing drawing) =>
        drawing.MainPath?.ToPath().Length
        ?? (drawing.Exits.Count == 2 ? drawing.Exits[0].Pose.Position.DistanceTo(drawing.Exits[1].Pose.Position) : null);
}
