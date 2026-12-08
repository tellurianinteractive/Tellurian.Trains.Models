using System.Text.Json;
using System.Text.Json.Serialization;
using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Models.Drawings;

/// <summary>Writes an <see cref="Angle"/> as a plain number of degrees, rounded as <see cref="RoundedNumberJsonConverter"/> rounds.</summary>
public sealed class AngleJsonConverter : JsonConverter<Angle>
{
    /// <inheritdoc/>
    public override Angle Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => new(reader.GetDouble());

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, Angle value, JsonSerializerOptions options) => writer.WriteNumberValue(RoundedNumberJsonConverter.Round(value.Degrees));
}
