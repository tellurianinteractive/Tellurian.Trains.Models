using Tellurian.Trains.Models.Layouts;
using Tellurian.Trains.Models.Layouts.Json;

namespace Tellurian.Trains.Models.Drawings.Json;

/// <summary>
/// Reads Module Draw's locality drawing files (<c>.locality.json</c>, <c>.hall.json</c> as before, and <c>.tdhall</c> of Module Draw 0.4 and earlier), of any schema
/// version up to the current one.
/// </summary>
public sealed class LocalityDrawingImporter : IImporter<LocalityDrawing>
{
    /// <inheritdoc/>
    public string ResourceKey => "ModuleDrawLocalityDrawing";

    /// <inheritdoc/>
    public IReadOnlyList<string> FileExtensions { get; } = [DrawingFileFormat.JsonExtension, DrawingFileFormat.LegacyExtension(DrawingFileKind.Locality)];

    /// <inheritdoc/>
    public bool CanImport(string fileName, ReadOnlySpan<byte> content) => DrawingFileReader.IsOfKind(content, DrawingFileKind.Locality);

    /// <inheritdoc/>
    public async Task<ImportResult<LocalityDrawing>> ImportAsync(Stream stream, string fileName, CancellationToken cancellationToken = default) =>
        Import(await DrawingFileReader.ReadTextAsync(stream, cancellationToken).ConfigureAwait(false));

    /// <summary>The locality in <paramref name="json"/>, the text of a locality drawing file; or a failure saying why not.</summary>
    public ImportResult<LocalityDrawing> Import(string json) =>
        DrawingFileReader.Read(json, DrawingFileKind.Locality, DrawingJsonContext.Default.LocalityDrawing);
}
