using Tellurian.Trains.Models.Layouts;
using Tellurian.Trains.Models.Layouts.Json;

namespace Tellurian.Trains.Models.Drawings.Json;

/// <summary>
/// Reads Module Draw's layout drawing files (<c>.layoutdrawing.json</c>, and <c>.hallplan.json</c> as before) of schema version 2: the layout drawing with its locality and its
/// layout, whose references are restored. Earlier layout drawing files are refused; no released version of Module Draw made
/// them. The planner reads only the layout of a layout drawing file, with <see cref="LayoutDrawingFile.ReadLayout"/>.
/// </summary>
public sealed class LayoutDrawingImporter : IImporter<LayoutDrawing>
{
    /// <inheritdoc/>
    public string ResourceKey => "ModuleDrawLayoutDrawing";

    /// <inheritdoc/>
    public IReadOnlyList<string> FileExtensions { get; } = [DrawingFileFormat.JsonExtension, DrawingFileFormat.LegacyExtension(DrawingFileKind.Layout)];

    /// <inheritdoc/>
    public bool CanImport(string fileName, ReadOnlySpan<byte> content) => DrawingFileReader.IsOfKind(content, DrawingFileKind.Layout);

    /// <inheritdoc/>
    public async Task<ImportResult<LayoutDrawing>> ImportAsync(Stream stream, string fileName, CancellationToken cancellationToken = default) =>
        Import(await DrawingFileReader.ReadTextAsync(stream, cancellationToken).ConfigureAwait(false));

    /// <summary>The layout drawing in <paramref name="json"/>, the text of a layout drawing file; or a failure saying why not.</summary>
    public ImportResult<LayoutDrawing> Import(string json) =>
        DrawingFileReader.Read(json, DrawingFileKind.Layout, DrawingJsonContext.Default.LayoutDrawing);
}
