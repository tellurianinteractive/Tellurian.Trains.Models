namespace Tellurian.Trains.Models.Drawings.Json;

/// <summary>A file that <see cref="DrawingImport"/> couldn't import, and why.</summary>
public sealed record ImportProblem(string Name, string Message);
