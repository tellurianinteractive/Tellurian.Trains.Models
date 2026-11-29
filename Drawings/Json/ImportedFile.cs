namespace Tellurian.Trains.Models.Drawings.Json;

/// <summary>A drawing file read by <see cref="DrawingImport"/>; its envelope is checked, its content not yet.</summary>
public sealed record ImportedFile(string Name, DrawingFileHeader Header, string Json);
