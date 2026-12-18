using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tellurian.Trains.Models.Drawings;

/// <summary>
/// A layout and where it stands in a locality (<c>LayoutsLayerSurvey.md</c> 2.8). The <see cref="Layout"/> is the drawn
/// layout: the operating layout with the modules, the lines that order them, the joints, and the end profiles, standards
/// and overrides they need; the planner takes the result of it (<c>layoutDrawing.Layout.ToLayout()</c>). The layout drawing adds the
/// locality, where each connected group stands in it (<see cref="Anchors"/>), and what only matters for setting up in that
/// locality. Module poses are not stored: they follow from the anchors and the lines.
/// </summary>
/// <remarks>
/// A document of its own, with a <see cref="Guid"/>, written in layout drawing files. The layout is written there as
/// <c>content.layout</c> with the layout's own JSON options (<see cref="LayoutDrawingContent.ToBlock"/>), so that what the planner
/// reads from a layout drawing file (<see cref="LayoutDrawingFile.ReadLayoutDrawingContent"/>) is what was written. When it is written, the
/// layout's <see cref="Layout.SourceId"/> and <see cref="Layout.SourceRevision"/> are this layout drawing's id and revision.
/// </remarks>
public sealed class LayoutDrawing : LayoutPart
{
    /// <summary>The identity of the layout drawing, the same in every file it is written to.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public required Guid Id { get; set; }

    /// <summary>What the layout drawing is called, e.g. the name of the meeting.</summary>
    public required string Name { get; set; }

    /// <summary>A note for the reader.</summary>
    public string? Note { get; set; }

    /// <summary>An embedded copy of the locality drawing (HA-5); written as <c>hall</c>, as before the rename.</summary>
    [JsonPropertyName("hall")]
    public required LocalityDrawing Locality { get; set; }

    /// <summary>
    /// The layout set up in the locality, as drawn. Its <see cref="LayoutDrawingContent.PreferredStandard"/> is the layout drawing's
    /// primary standard, which also tells the scale.
    /// </summary>
    [JsonConverter(typeof(LayoutDrawingContentJsonConverter))]
    public required LayoutDrawingContent Layout { get; set; }

    /// <summary>Where each connected group of the layout stands in the locality: one per main line (HP-5).</summary>
    public List<Anchor> Anchors { get; set; } = [];

    /// <summary>Further standards accepted in the layout drawing, besides the layout's preferred one (HP-1).</summary>
    public List<CatalogueReference> AcceptedStandards { get; set; } = [];

    /// <summary>Add-ons the layout drawing prefers; modules that don't meet them are warned about (VA-14).</summary>
    public List<CatalogueReference> PreferredAddOns { get; set; } = [];

    /// <summary>Tolerances and defaults.</summary>
    public LayoutDrawingSettings Settings { get; set; } = new();

    /// <summary>Areas where visitors have access (HP-17).</summary>
    public List<PublicArea> PublicAreas { get; set; } = [];

    /// <summary>Areas of the locality reserved for something else at the meeting, e.g. another layout, where the modules shouldn't stand.</summary>
    public List<ReservedArea> ReservedAreas { get; set; } = [];

    /// <summary>Paths for train drivers to walk along (HP-18).</summary>
    public List<WalkingPath> WalkingPaths { get; set; } = [];

    /// <summary>Warnings the planner has accepted (HP-15).</summary>
    public List<Acknowledgement> Acknowledgements { get; set; } = [];

    /// <summary>Counted up each time the layout drawing is saved as a new revision.</summary>
    public int Revision { get; set; }

    /// <summary>Who saved the layout drawing, and the last date each of them did, newest first.</summary>
    public List<DrawingRevision> RevisionLog { get; set; } = [];

    /// <summary>What other systems keep about the layout drawing, with one entry per system; read and written back unchanged.</summary>
    public Dictionary<string, JsonElement>? ExternalReferences { get; set; }

    /// <summary>The primary standard: the layout's preferred one. Null when not stated.</summary>
    [JsonIgnore]
    public ModuleStandard? PrimaryStandard => Layout.PreferredStandard;

    /// <summary>The primary standard, when it has an id, and the further accepted standards, each once.</summary>
    public IEnumerable<CatalogueReference> AllAcceptedStandards()
    {
        var all = PrimaryStandard is { Id: Guid id } primary ? AcceptedStandards.Prepend(new(id, primary.ShortName)) : AcceptedStandards;
        return all.DistinctBy(s => s.Id);
    }

    /// <summary>Whether modules of the standard <paramref name="standardId"/> are accepted.</summary>
    public bool IsAccepted(Guid standardId) => AllAcceptedStandards().Any(s => s.Id == standardId);

    /// <summary>The anchor of the main line <paramref name="lineId"/>, if any.</summary>
    public Anchor? FindAnchor(int lineId) => Anchors.FirstOrDefault(a => a.LineId == lineId);

    /// <summary>Adds <paramref name="area"/>, giving it the next id unless it has one not in use; returns it.</summary>
    public PublicArea Add(PublicArea area) => Add(PublicAreas, area, a => a.Id, (a, id) => a.Id = id);

    /// <summary>Adds <paramref name="area"/>, giving it the next id unless it has one not in use; returns it.</summary>
    public ReservedArea Add(ReservedArea area) => Add(ReservedAreas, area, a => a.Id, (a, id) => a.Id = id);

    /// <summary>Adds <paramref name="path"/>, giving it the next id unless it has one not in use; returns it.</summary>
    public WalkingPath Add(WalkingPath path) => Add(WalkingPaths, path, p => p.Id, (p, id) => p.Id = id);

    /// <summary>Adds <paramref name="acknowledgement"/>, giving it the next id unless it has one not in use; returns it.</summary>
    public Acknowledgement Add(Acknowledgement acknowledgement) => Add(Acknowledgements, acknowledgement, a => a.Id, (a, id) => a.Id = id);

    /// <summary>
    /// A copy with copies of what the layout drawing owns: the locality, the layout (copied through its JSON form, with its
    /// references restored), the anchors, areas, paths, acknowledgements, lists and external references.
    /// </summary>
    public override LayoutDrawing Copy()
    {
        var copy = (LayoutDrawing)base.Copy();
        copy.Locality = Locality.Copy();
        copy.Layout = Layout.Copy();
        copy.Anchors = [.. Anchors.Select(a => a.Copy())];
        copy.AcceptedStandards = [.. AcceptedStandards];
        copy.PreferredAddOns = [.. PreferredAddOns];
        copy.PublicAreas = [.. PublicAreas.Select(a => a.Copy())];
        copy.ReservedAreas = [.. ReservedAreas.Select(a => a.Copy())];
        copy.WalkingPaths = [.. WalkingPaths.Select(p => p.Copy())];
        copy.Acknowledgements = [.. Acknowledgements.Select(a => a.Copy())];
        copy.RevisionLog = [.. RevisionLog];
        copy.ExternalReferences = ExternalReferences is null ? null : new(ExternalReferences);
        return copy;
    }

    /// <summary>
    /// What a layout drawing file holds for this layout drawing saved as <paramref name="revision"/>: a copy that shares what the
    /// layout drawing owns, with <paramref name="revisionLog"/>, and a layout object of its own that has the layout drawing's id and
    /// <paramref name="revision"/> as <see cref="Layout.SourceId"/> and <see cref="Layout.SourceRevision"/>, and the layout
    /// drawing's name when it has none. This layout drawing is not changed.
    /// </summary>
    public LayoutDrawing Written(int revision, IEnumerable<DrawingRevision> revisionLog)
    {
        ArgumentNullException.ThrowIfNull(revisionLog);
        var written = (LayoutDrawing)MemberwiseClone();
        written.Revision = revision;
        written.RevisionLog = [.. revisionLog];
        var drawn = Layout.Copy();
        drawn.Layout.SourceId = Id;
        drawn.Layout.SourceRevision = revision;
        if (string.IsNullOrWhiteSpace(drawn.Layout.Name)) drawn.Layout.Name = Name;
        written.Layout = drawn;
        return written;
    }

    /// <inheritdoc/>
    public override string ToString() => Name;

    private static T Add<T>(List<T> items, T item, Func<T, int> idOf, Action<T, int> setId)
    {
        ArgumentNullException.ThrowIfNull(item);
        var id = idOf(item);
        if (id <= 0 || items.Any(i => idOf(i) == id)) setId(item, items.Count == 0 ? 1 : Math.Max(0, items.Max(idOf)) + 1);
        items.Add(item);
        return item;
    }
}
