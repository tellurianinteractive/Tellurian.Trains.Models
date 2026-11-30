namespace Tellurian.Trains.Models.Drawings.Json.Tests;

/// <summary>
/// A drawing file kind that must be given and one that may be left out, to serialise with
/// <see cref="CamelCaseEnumConverterJsonContext"/>.
/// </summary>
internal sealed record DrawingFileKinds(DrawingFileKind Kind, DrawingFileKind? OptionalKind);
