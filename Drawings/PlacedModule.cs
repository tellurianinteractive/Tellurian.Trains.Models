using System.Text.Json;
using System.Text.Json.Serialization;
using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Models.Drawings;

/// <summary>
/// A module set up in a <see cref="Layout"/>, as it was when it was placed. Every module of the layout drawing is listed,
/// also the plain-line ones that are only part of the distance of a <see cref="TrackStretch"/>. What is decided for the
/// layout is on the module's <see cref="Module.OperationLocation"/> and its tracks.
/// </summary>
public sealed class PlacedModule : LayoutPart
{
    /// <summary>The identity of the module within the layout, which stretches refer to. Given once and never changed.</summary>
    public int Id { get; set; }

    /// <summary>
    /// The module itself. When it is updated from its source, what it is is copied onto it and what is decided stays.
    /// Set here, the module is placed in a layout, which decides how it is written (<see cref="Module.IsPlaced"/>).
    /// </summary>
    public required Module Module
    {
        get;
        set { field = value; if (value is not null) value.IsPlaced = true; }
    }

    /// <summary>How the module's name is written in the layout drawing: on it, in a floating label, or as fits (HP-9).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public ModuleLabelPlacement LabelPlacement { get; set; }

    /// <summary>
    /// Where the planner has put the module's floating label: its centre in the module's coordinates, so that it follows
    /// the module when it moves; null when it is placed automatically, beside the module where it is free.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Point? LabelPosition { get; set; }

    /// <summary>
    /// The name of the person who brings the module to the meeting and is responsible for it there; null when not known.
    /// Always a person, never a group, and not necessarily an owner of the module (<see cref="Module.ModuleOwners"/>).
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ResponsiblePerson { get; set; }

    /// <summary>
    /// What other systems keep about the module, with one entry per system, copied unchanged from its source, e.g. the
    /// Module Registry's module id. An import uses it to find the same module again.
    /// </summary>
    public Dictionary<string, JsonElement>? ExternalReferences { get; set; }

    /// <summary>
    /// A copy with the same module and the label written as given (HP-9): for an edited layout drawing, which shares the
    /// modules with the one before it.
    /// </summary>
    public PlacedModule WithLabel(ModuleLabelPlacement placement, Point? position)
    {
        var copy = (PlacedModule)base.Copy();
        copy.LabelPlacement = placement;
        copy.LabelPosition = position;
        return copy;
    }

    /// <summary>
    /// A copy with the same module and <paramref name="name"/> as the person who brings it, none when it is blank: for an
    /// edited layout drawing, which shares the modules with the one before it.
    /// </summary>
    public PlacedModule WithResponsiblePerson(string? name)
    {
        var copy = (PlacedModule)base.Copy();
        copy.ResponsiblePerson = string.IsNullOrWhiteSpace(name) ? null : name.Trim();
        return copy;
    }

    /// <summary>A copy with a copy of the module.</summary>
    public override PlacedModule Copy()
    {
        var copy = (PlacedModule)base.Copy();
        copy.Module = Module.Copy();
        copy.ExternalReferences = ExternalReferences is null ? null : new(ExternalReferences);
        return copy;
    }

    /// <inheritdoc/>
    public override string ToString() => Module.ToString();
}
