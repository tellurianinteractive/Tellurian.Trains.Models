using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tellurian.Trains.Models.Drawings.Json;

/// <summary>
/// Writes enum values as camelCase strings, e.g. <c>"endProfile"</c>, <c>"twoRail"</c>. Not used for drawing files, which
/// have their enum values as in the code (<see cref="DrawingJsonContext"/>); the app uses it for what it stores itself
/// and exchanges with its scripts.
/// </summary>
/// <remarks>
/// A member with <see cref="JsonStringEnumMemberNameAttribute"/> is written as the camelCase of that name, so a renamed
/// member keeps the value written before the rename, e.g. <c>"hall"</c> and <c>"hallPlan"</c> for
/// <see cref="DrawingFileKind.Locality"/> and <see cref="DrawingFileKind.Layout"/>. Reading accepts both the attribute's
/// name and the member's name, in any case. Values that are no single member, such as combined flags, are read and
/// written the way <see cref="JsonStringEnumConverter{TEnum}"/> with the camelCase naming policy does it.
/// </remarks>
public sealed class CamelCaseEnumConverter<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicFields)] TEnum>() : JsonConverter<TEnum>
    where TEnum : struct, Enum
{
    private static readonly Dictionary<TEnum, string> WrittenNames = CreateWrittenNames();
    private static readonly Dictionary<string, TEnum> ValuesByName = CreateValuesByName();

    /// <inheritdoc/>
    public override TEnum Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType == JsonTokenType.String && reader.GetString() is { } value && ValuesByName.TryGetValue(value, out var member)
            ? member
            : Fallback(options).Read(ref reader, typeToConvert, options);

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, TEnum value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        if (WrittenNames.TryGetValue(value, out var name)) writer.WriteStringValue(name);
        else Fallback(options).Write(writer, value, options);
    }

    /// <inheritdoc/>
    public override TEnum ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.GetString() is { } value && ValuesByName.TryGetValue(value, out var member)
            ? member
            : Fallback(options).ReadAsPropertyName(ref reader, typeToConvert, options);

    /// <inheritdoc/>
    public override void WriteAsPropertyName(Utf8JsonWriter writer, TEnum value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        if (WrittenNames.TryGetValue(value, out var name)) writer.WritePropertyName(name);
        else Fallback(options).WriteAsPropertyName(writer, value, options);
    }

    private static JsonConverter<TEnum> Fallback(JsonSerializerOptions options) =>
        (JsonConverter<TEnum>)new JsonStringEnumConverter<TEnum>(JsonNamingPolicy.CamelCase).CreateConverter(typeof(TEnum), options);

    private static Dictionary<TEnum, string> CreateWrittenNames()
    {
        var written = new Dictionary<TEnum, string>();
        foreach (var (value, name, memberName) in Members())
        {
            written.TryAdd(value, JsonNamingPolicy.CamelCase.ConvertName(memberName ?? name));
        }
        return written;
    }

    private static Dictionary<string, TEnum> CreateValuesByName()
    {
        Dictionary<string, TEnum> read = [with(StringComparer.OrdinalIgnoreCase)];
        foreach (var (value, name, memberName) in Members())
        {
            read.TryAdd(name, value);
            if (memberName is not null) read.TryAdd(memberName, value);
        }
        return read;
    }

    private static IEnumerable<(TEnum Value, string Name, string? MemberName)> Members() =>
        typeof(TEnum).GetFields(BindingFlags.Public | BindingFlags.Static).Select(field =>
            ((TEnum)field.GetValue(null)!, field.Name, field.GetCustomAttribute<JsonStringEnumMemberNameAttribute>()?.Name));
}
