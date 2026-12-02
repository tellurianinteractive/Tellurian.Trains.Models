namespace Tellurian.Trains.Models.Drawings;

/// <summary>An exit of a module in a layout drawing wired for rail systems the layout doesn't take (<see cref="LayoutRails"/>).</summary>
/// <param name="ModuleId">The module's id in the layout (<see cref="PlacedModule.Id"/>).</param>
/// <param name="Exit">The exit, by side and number.</param>
/// <param name="EndProfile">The end profile at the exit.</param>
/// <param name="RailSystems">The rail systems the exit is wired for (<see cref="ModuleExit.EffectiveRailSystems"/>).</param>
public sealed record RailSystemMismatch(int ModuleId, ExitPlace Exit, CatalogueReference EndProfile, IReadOnlyList<RailSystem> RailSystems);
