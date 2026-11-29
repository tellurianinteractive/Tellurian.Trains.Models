namespace Tellurian.Trains.Models.Timetables.Json;

internal static class SeedData
{
    public static Stream Open(string resourceName) =>
        typeof(SeedData).Assembly.GetManifestResourceStream(resourceName) ??
        throw new InvalidOperationException($"The embedded seed data '{resourceName}' is missing.");
}
