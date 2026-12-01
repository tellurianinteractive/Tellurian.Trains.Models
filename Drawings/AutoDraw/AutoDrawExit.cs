
namespace Tellurian.Trains.Models.Drawings;

/// <summary>
/// An exit as registered in the Module Registry (<c>ModuleExit</c>). An exit with the end profile
/// for internal joints (Module Draw's auto-draw) is an internal joint between sections, not an exit.
/// </summary>
public sealed record AutoDrawExit : ExtensibleRecord
{
    /// <summary>The exit label, unique within the module.</summary>
    public required string Label { get; init; }
    /// <summary>The side of the module the exit is on.</summary>
    public ExitSide Direction { get; init; }

    /// <summary>
    /// The end profile designation, e.g. "FREMO-H0-B96"; empty, without <see cref="EndProfileId"/>, for an end plate that
    /// has no end profile yet when <see cref="AutoDrawParameters.PlateWidth"/> is given.
    /// </summary>
    public required string EndProfile { get; init; }

    /// <summary>The end profile id in the catalogue, if known; takes precedence over the designation.</summary>
    public Guid? EndProfileId { get; init; }

    /// <summary>
    /// How far the end profile's centre line is from the centre of the end plate, in end view X (positive towards the
    /// plate's right corner, as seen from outside), mm.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public double PlateOffset { get; init; }

    /// <summary>
    /// The label of the exit whose end plate this exit is on, beside that exit's end profile; null for an exit with an end
    /// plate of its own. One plate can carry several end profiles, each at its own <see cref="PlateOffset"/>.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? OnPlateOf { get; init; }

    /// <summary>Whether the exit has no end profile yet: only its end plate is drawn.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool HasNoEndProfile => EndProfileId is null && string.IsNullOrWhiteSpace(EndProfile);
}
