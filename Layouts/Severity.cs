using System.Globalization;
using System.Resources;

namespace Tellurian.Trains.Models.Layouts;

/// <summary>
/// Specifies the severity level of a message.
/// </summary>
public enum Severity
{
    /// <summary>
    /// No severity.
    /// </summary>
    None = 0,

    /// <summary>
    /// Informational message.
    /// </summary>
    Information = 1,

    /// <summary>
    /// Warning message.
    /// </summary>
    Warning = 2,

    /// <summary>
    /// Error message.
    /// </summary>
    Error = 3,

    /// <summary>
    /// System message.
    /// </summary>
    System = 4
}

internal static class SeverityExtensions
{
    private static readonly ResourceManager Severities =
        new("Tellurian.Trains.Models.Layouts.Resources.Severities", typeof(Severity).Assembly);

    public static string ToLanguageString(this Severity me, CultureInfo culture) =>
        Severities.GetString(me.ToString(), culture) ?? string.Empty;
}
