using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tellurian.Trains.Models.Drawings;

/// <summary>
/// A locality in a catalogue: a place where layouts are set up, such as a meeting venue of the Module Registry, with its
/// locality drawing when there is one. The locality is the entry and the drawing is optional, as in the Module Registry,
/// where a venue is known before anyone has drawn it: a locality without a drawing can be drawn, and the drawing keeps the
/// locality's id, name, address and external references.
/// </summary>
public sealed record CatalogueLocality : ExtensibleRecord
{
    /// <summary>The id; a drawing of the locality has the same id.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public required Guid Id { get; init; }

    /// <summary>The name, e.g. <c>Folkets hus</c>.</summary>
    public required string Name { get; init; }

    /// <summary>The address on one line, if known.</summary>
    public string? Address { get; init; }

    /// <summary>The country the locality is in (ISO 3166 two-letter code), if known.</summary>
    public string? Country { get; init; }

    /// <summary>The locality drawing, or null when the locality isn't drawn yet.</summary>
    public LocalityDrawing? Drawing { get; init; }

    /// <summary>What other systems keep about the locality, with one entry per system; the Module Registry's has <see cref="Layouts.ExternalReferences.LocalityId"/>.</summary>
    public IReadOnlyDictionary<string, JsonElement>? ExternalReferences { get; init; }

    /// <summary>Whether the locality has a drawing.</summary>
    [JsonIgnore]
    public bool HasDrawing => Drawing is not null;

    /// <summary>Whether the locality is in <paramref name="country"/> (a two-letter code); one without a country is in none.</summary>
    public bool IsIn(string? country) =>
        !string.IsNullOrWhiteSpace(country) && Country is { } own && string.Equals(own.Trim(), country.Trim(), StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// A new drawing of the locality: a rectangle of <paramref name="width"/> by <paramref name="depth"/> millimetres with
    /// the locality's id, name, address and external references.
    /// </summary>
    public LocalityDrawing NewDrawing(double width, double depth)
    {
        var drawing = LocalityDrawing.Rectangle(Name, width, depth, Id);
        drawing.Address = Address;
        drawing.ExternalReferences = ExternalReferences is null ? null : new(ExternalReferences);
        return drawing;
    }

    /// <summary>
    /// The locality with <paramref name="drawing"/> as its drawing; the drawing is a copy with the locality's id, and the
    /// external references of both, those of the locality taking precedence.
    /// </summary>
    public CatalogueLocality WithDrawing(LocalityDrawing drawing)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        var copy = drawing.Copy();
        copy.Id = Id;
        copy.ExternalReferences = MergedReferences(copy.ExternalReferences, ExternalReferences);
        return this with { Drawing = copy };
    }

    /// <summary>
    /// The locality a drawing is of, for a drawing saved in a catalogue that doesn't have the locality: the drawing's id,
    /// name, address and external references.
    /// </summary>
    public static CatalogueLocality Of(LocalityDrawing drawing)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        return new()
        {
            Id = drawing.Id,
            Name = drawing.Name,
            Address = drawing.Address,
            ExternalReferences = drawing.ExternalReferences is null ? null : new Dictionary<string, JsonElement>(drawing.ExternalReferences),
            Drawing = drawing.Copy(),
        };
    }

    /// <summary>
    /// An imported locality taken into a catalogue that has <paramref name="existing"/> with the same id: the imported one,
    /// with the existing drawing kept when the imported locality has none, or a drawing of a lower revision. Importing
    /// never replaces a drawing with no drawing. The other systems' references of the existing are kept.
    /// </summary>
    public static CatalogueLocality Merged(CatalogueLocality existing, CatalogueLocality imported)
    {
        ArgumentNullException.ThrowIfNull(existing);
        ArgumentNullException.ThrowIfNull(imported);
        var merged = imported with { ExternalReferences = MergedReferences(existing.ExternalReferences, imported.ExternalReferences) };
        return existing.Drawing is { } drawing && (imported.Drawing is null || drawing.Revision > imported.Drawing.Revision)
            ? merged.WithDrawing(drawing)
            : merged.Drawing is { } importedDrawing ? merged.WithDrawing(importedDrawing) : merged;
    }

    /// <summary>The references of both, those of <paramref name="preferred"/> taking precedence; null when neither has any.</summary>
    private static Dictionary<string, JsonElement>? MergedReferences(IReadOnlyDictionary<string, JsonElement>? other, IReadOnlyDictionary<string, JsonElement>? preferred)
    {
        if (other is not { Count: > 0 } && preferred is not { Count: > 0 }) return null;
        var merged = other is null ? [] : new Dictionary<string, JsonElement>(other);
        if (preferred is not null) foreach (var (system, entry) in preferred) merged[system] = entry;
        return merged;
    }

    /// <summary>The name.</summary>
    public override string ToString() => Name;
}
