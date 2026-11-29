namespace Tellurian.Trains.Models.Drawings.Json;

/// <summary>A drawing file couldn't be read; <see cref="Error"/> tells why.</summary>
public sealed class DrawingFileException(DrawingFileError error, string message, Exception? innerException = null)
    : Exception(message, innerException)
{
    /// <summary>Why the file couldn't be read.</summary>
    public DrawingFileError Error { get; } = error;
}
