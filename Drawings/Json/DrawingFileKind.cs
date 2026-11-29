using System.Text.Json.Serialization;

namespace Tellurian.Trains.Models.Drawings.Json;

/// <summary>
/// The kinds of drawing files (spec §6), stored as <c>kind</c> in the file envelope. The value written for each kind is
/// <see cref="DrawingFileFormat.KindValue"/>: <see cref="Locality"/> and <see cref="Layout"/> keep the values of the
/// files written before they were renamed, <c>Hall</c> and <c>HallPlan</c>.
/// </summary>
public enum DrawingFileKind
{
    /// <summary>An end profile file.</summary>
    EndProfile,
    /// <summary>A module file: one module with its drawing.</summary>
    Module,
    /// <summary>A locality drawing file: the room that modules are set up in.</summary>
    [JsonStringEnumMemberName(DrawingFileFormat.LocalityKindValue)]
    Locality,
    /// <summary>A layout drawing file: modules placed in a locality.</summary>
    [JsonStringEnumMemberName(DrawingFileFormat.LayoutKindValue)]
    Layout,
    /// <summary>A catalogue file of standards, add-ons and end profiles.</summary>
    Catalogue,
}
