using System.Text.Json.Serialization;

namespace Tellurian.Trains.Models.Drawings.Json;

/// <summary>
/// Source-generated JSON metadata for the content of Module Draw's drawing files; trim and AOT safe. The envelope is
/// written by <see cref="FileEnvelope"/>; <see cref="DrawingFile{TContent}"/> describes the whole file for the JSON
/// Schemas (<see cref="DrawingFileSchema"/>). Enum values are written as in the code, e.g. <c>TwoRail</c>; values in
/// another case, as earlier versions wrote them, are read. Grows kind by kind as the drawing types move here
/// (<c>LayoutsLayerSurvey.md</c> §7 step 5).
/// </summary>
/// <remarks>
/// The options are those Module Draw's files have always been written with, so that a file read and written again is
/// unchanged. An app with drawing types of its own that embed these (Module Draw while its module and locality types
/// remain there) uses the same options and the public converters in <c>Tellurian.Trains.Models.Drawings</c>.
/// </remarks>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    WriteIndented = true,
    UseStringEnumConverter = true,
    RespectNullableAnnotations = true,
    RespectRequiredConstructorParameters = true,
    Converters =
    [
        typeof(PointJsonConverter),
        typeof(AngleJsonConverter),
        typeof(PoseJsonConverter),
        typeof(RoundedNumberJsonConverter),
    ])]
[JsonSerializable(typeof(EndProfile))]
[JsonSerializable(typeof(Tellurian.Trains.Models.Drawings.Catalogue))]
[JsonSerializable(typeof(Tellurian.Trains.Models.Drawings.LocalityDrawing))]
[JsonSerializable(typeof(Tellurian.Trains.Models.Drawings.LayoutDrawing))]
[JsonSerializable(typeof(ModuleFileContent))]
[JsonSerializable(typeof(IReadOnlyList<DrawingRevision>))]
[JsonSerializable(typeof(DrawingFile<EndProfile>))]
[JsonSerializable(typeof(DrawingFile<ModuleFileContent>))]
[JsonSerializable(typeof(DrawingFile<Tellurian.Trains.Models.Drawings.Catalogue>))]
[JsonSerializable(typeof(DrawingFile<Tellurian.Trains.Models.Drawings.LocalityDrawing>))]
[JsonSerializable(typeof(DrawingFile<Tellurian.Trains.Models.Drawings.LayoutDrawing>))]
[JsonSerializable(typeof(Tellurian.Trains.Models.Drawings.ModuleStandard), TypeInfoPropertyName = "SharedModuleStandard")]
[JsonSerializable(typeof(Scale), TypeInfoPropertyName = "SharedScale")]
[JsonSerializable(typeof(DrawingFileKind))]
public sealed partial class DrawingJsonContext : JsonSerializerContext;
