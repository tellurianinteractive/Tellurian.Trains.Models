using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tellurian.Trains.Models.Timetables.Tests;

/// <summary>
/// Diagnostic helpers for <see cref="ImportResult{T}"/> in tests. They serialise with reflection,
/// which is why they live here and not in the trimmed and AOT-compatible model.
/// </summary>
internal static class ImportResultExtensions
{
    static readonly JsonSerializerOptions Options = new() { WriteIndented = true, ReferenceHandler = ReferenceHandler.Preserve };

    /// <summary>
    /// Serialises the import result to a JSON string.
    /// </summary>
    public static string Json<T>(this ImportResult<T> me) => JsonSerializer.Serialize(me, Options);

    /// <summary>
    /// Writes the import result to a JSON file in the system's temp directory.
    /// </summary>
    public static void Write<T>(this ImportResult<T> me) =>
        File.WriteAllText(Path.Combine(Path.GetTempPath(), $"{me.Item}.json"), me.Json());
}
