using Tellurian.Trains.Models.Layouts;
using Tellurian.Trains.Models.Layouts.Json;

namespace Tellurian.Trains.Models.Drawings.Json;

/// <summary>
/// Writes Module Draw's layout drawing files (<c>.layoutdrawing.json</c>) at the current schema version, with the layout as
/// <c>content.layout</c> in the layout's own form, as the planner reads it (<see cref="LayoutDrawingFile.ReadLayout"/>). The
/// layout written has the layout drawing's id and revision as its <see cref="Layout.SourceId"/> and
/// <see cref="Layout.SourceRevision"/>, and the layout drawing's name when it has none of its own. A write that is a new
/// revision (<see cref="ExportOptions.IsRevision"/>) counts up <see cref="LayoutDrawing.Revision"/> and records who revised it
/// in <see cref="LayoutDrawing.RevisionLog"/>. The layout drawing given is not changed.
/// </summary>
public sealed class LayoutDrawingExporter : IExporter<LayoutDrawing>
{
    /// <inheritdoc/>
    public string ResourceKey => "ModuleDrawLayoutDrawing";

    /// <inheritdoc/>
    public string FileExtension => DrawingFileFormat.Extension(DrawingFileKind.Layout);

    /// <inheritdoc/>
    public string MediaType => DrawingFileFormat.MediaType;

    /// <inheritdoc/>
    public Task<ExportResult<LayoutDrawing>> ExportAsync(LayoutDrawing item, Stream destination, ExportOptions options, CancellationToken cancellationToken = default)
    {
        var written = Revise(item, options);
        return DrawingFileWriter.ToStreamAsync(written, DrawingFileWriter.Write(written, DrawingFileKind.Layout, DrawingJsonContext.Default.LayoutDrawing, options), destination, cancellationToken);
    }

    /// <summary>The text of the layout drawing file for <paramref name="item"/>, as <see cref="Revise"/> makes it.</summary>
    public string Write(LayoutDrawing item, ExportOptions options) =>
        DrawingFileWriter.Write(Revise(item, options), DrawingFileKind.Layout, DrawingJsonContext.Default.LayoutDrawing, options);

    /// <summary>
    /// What is written for <paramref name="item"/> (<see cref="LayoutDrawing.Written"/>): with <see cref="ExportOptions.IsRevision"/>
    /// the next revision and the log entry, otherwise its own; in both, its layout has the layout drawing's identity.
    /// </summary>
    public LayoutDrawing Revise(LayoutDrawing item, ExportOptions options)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(options);
        return options.IsRevision
            ? item.Written(item.Revision + 1, DrawingRevision.Record(item.RevisionLog, options.RevisedBy, DrawingFileWriter.RevisionDate(options)))
            : item.Written(item.Revision, item.RevisionLog);
    }
}
