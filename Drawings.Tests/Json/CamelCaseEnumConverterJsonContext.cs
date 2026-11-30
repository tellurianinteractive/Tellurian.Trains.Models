using System.Text.Json.Serialization;

namespace Tellurian.Trains.Models.Drawings.Json.Tests;

/// <summary>
/// Source-generated JSON metadata that uses <see cref="CamelCaseEnumConverter{TEnum}"/> the way Module Draw does: named
/// in the options, so that it also serves the nullable kind.
/// </summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    Converters = [typeof(CamelCaseEnumConverter<DrawingFileKind>)])]
[JsonSerializable(typeof(DrawingFileKinds))]
internal sealed partial class CamelCaseEnumConverterJsonContext : JsonSerializerContext;
