using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tellurian.Trains.Models.Drawings;

/// <summary>
/// Writes a number of a drawing file rounded to <see cref="Decimals"/> decimals, so that the noise of floating-point
/// arithmetic (<c>250.00000000000006</c>) and precision nobody can build to (<c>3719.695686662355</c>) are left out:
/// a ten-thousandth of a millimetre or a degree. Numbers are read as written.
/// </summary>
/// <remarks>
/// The rounding is far below the tolerances drawings are compared with (<see cref="ModuleGeometry.CornerTolerance"/>,
/// the fit tolerances of joints), and the same for every number, so that values that were equal stay equal.
/// </remarks>
public sealed class RoundedNumberJsonConverter : JsonConverter<double>
{
    /// <summary>The decimals a number is written with.</summary>
    public const int Decimals = 4;

    /// <summary>The value as written to a file: rounded to <see cref="Decimals"/> decimals, without negative zero.</summary>
    public static double Round(double value)
    {
        if (!double.IsFinite(value)) return value;
        var rounded = Math.Round(value, Decimals, MidpointRounding.AwayFromZero);
        return rounded == 0 ? 0 : rounded;
    }

    /// <inheritdoc/>
    public override double Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => reader.GetDouble();

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, double value, JsonSerializerOptions options) => writer.WriteNumberValue(Round(value));
}
