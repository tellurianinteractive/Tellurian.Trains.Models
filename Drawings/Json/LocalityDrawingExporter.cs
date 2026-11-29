using Tellurian.Trains.Models.Layouts;
using Tellurian.Trains.Models.Layouts.Json;

namespace Tellurian.Trains.Models.Drawings.Json;

/// <summary>
/// Writes Module Draw's locality drawing files (<c>.locality.json</c>) at the current schema version. A write that is a new revision
/// (<see cref="ExportOptions.IsRevision"/>) counts up <see cref="LocalityDrawing.Revision"/> and records who revised it in
/// <see cref="LocalityDrawing.RevisionLog"/>; the locality given is not changed.
/// </summary>
public sealed class LocalityDrawingExporter : IExporter<LocalityDrawing>
{
    /// <inheritdoc/>
    public string ResourceKey => "ModuleDrawLocalityDrawing";

    /// <inheritdoc/>
    public string FileExtension => DrawingFileFormat.Extension(DrawingFileKind.Locality);

    /// <inheritdoc/>
    public string MediaType => DrawingFileFormat.MediaType;

    /// <inheritdoc/>
    public Task<ExportResult<LocalityDrawing>> ExportAsync(LocalityDrawing item, Stream destination, ExportOptions options, CancellationToken cancellationToken = default)
    {
        var written = Revise(item, options);
        return DrawingFileWriter.ToStreamAsync(written, DrawingFileWriter.Write(written, DrawingFileKind.Locality, DrawingJsonContext.Default.LocalityDrawing, options), destination, cancellationToken);
    }

    /// <summary>The text of the locality drawing file for <paramref name="item"/>, as <see cref="Revise"/> makes it.</summary>
    public string Write(LocalityDrawing item, ExportOptions options) =>
        DrawingFileWriter.Write(Revise(item, options), DrawingFileKind.Locality, DrawingJsonContext.Default.LocalityDrawing, options);

    /// <summary>
    /// What is written for <paramref name="item"/>: with <see cref="ExportOptions.IsRevision"/> a copy with the next
    /// revision and the log entry; otherwise <paramref name="item"/> itself.
    /// </summary>
    public LocalityDrawing Revise(LocalityDrawing item, ExportOptions options)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(options);
        if (!options.IsRevision) return item;
        return item.With(h =>
        {
            h.Revision = item.Revision + 1;
            h.RevisionLog = [.. DrawingRevision.Record(item.RevisionLog, options.RevisedBy, DrawingFileWriter.RevisionDate(options))];
        });
    }
}
