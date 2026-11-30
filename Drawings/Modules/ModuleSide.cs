namespace Tellurian.Trains.Models.Drawings;

/// <summary>
/// The outline between two consecutive end plates, walking counter-clockwise around the module:
/// from the right corner of the plate it starts at to the left corner of the plate it ends at (corners as seen standing
/// outside the plate). An end-of-line module's only side starts and ends at its one plate.
/// A plate is referred to by its id (<see cref="FromPlate"/>, <see cref="ToPlate"/>) when it is drawn, or else by the exit
/// it belongs to, by side and number (<see cref="ExitPlace"/>), as a layout drawing does, not by its label, which is
/// text for the reader and may be changed.
/// </summary>
public sealed class ModuleSide : LayoutPart
{
    /// <summary>The exit whose end plate the side starts at; null when it starts at a drawn plate without exits.</summary>
    public ExitPlace? FromExit { get; set; }
    /// <summary>The exit whose end plate the side ends at; null when it ends at a drawn plate without exits.</summary>
    public ExitPlace? ToExit { get; set; }
    /// <summary>The drawn end plate the side starts at (<see cref="ModuleEndPlate.Id"/>); takes precedence over <see cref="FromExit"/>.</summary>
    public int? FromPlate { get; set; }
    /// <summary>The drawn end plate the side ends at (<see cref="ModuleEndPlate.Id"/>); takes precedence over <see cref="ToExit"/>.</summary>
    public int? ToPlate { get; set; }
    /// <summary>Whether the side is generated or drawn by hand.</summary>
    public SideMode Mode { get; set; }

    /// <summary>The geometry, also stored for auto sides so that files can be shown without regenerating.</summary>
    public required PathDrawing Path { get; set; }

    /// <inheritdoc/>
    public override ModuleSide Copy() => (ModuleSide)base.Copy();
}
