namespace Tellurian.Trains.Models.Timetables;

/// <summary>
/// Represents a text in a specific language
/// </summary>
/// <param name="Text"></param>
/// <param name="LanguageCode"></param>
public record LocalizedText(string Text, string LanguageCode);
