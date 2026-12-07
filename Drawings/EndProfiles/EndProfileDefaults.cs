namespace Tellurian.Trains.Models.Drawings;

/// <summary>
/// What an end profile is the default for (<see cref="EndProfile.IsDefault"/>): its scale, its plate width in whole
/// millimetres and its number of tracks.
/// </summary>
/// <param name="Scale">The short name of the scale, e.g. "H0".</param>
/// <param name="Width">The plate width, whole millimetres (<see cref="EndProfileAnalysis.PlateWidth"/>).</param>
/// <param name="Tracks">The number of tracks.</param>
public sealed record EndProfileDefaultKey(string Scale, int Width, int Tracks);

/// <summary>
/// The default end profiles (<see cref="EndProfile.IsDefault"/>): at most one for each scale, plate width and number of
/// tracks, the one to choose when several end profiles fit a plate equally well. Only drawn end profiles have a width
/// and tracks, so only they can be compared.
/// </summary>
public static class EndProfileDefaults
{
    /// <summary>What <paramref name="profile"/> is a default for; null when it isn't drawn (no outline or no tracks).</summary>
    public static EndProfileDefaultKey? Key(EndProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        var width = EndProfileAnalysis.PlateWidth(profile);
        return width > 0 && profile.Tracks.Count > 0
            ? new(profile.Scale.Trim(), (int)Math.Round(width, MidpointRounding.AwayFromZero), profile.Tracks.Count)
            : null;
    }

    /// <summary>Whether <paramref name="first"/> and <paramref name="second"/> have the same scale, plate width and number of tracks.</summary>
    public static bool AreAlike(EndProfile first, EndProfile second) =>
        Key(first) is { } key && Key(second) is { } other && Same(key, other);

    /// <summary>
    /// The default end profiles among <paramref name="profiles"/> that another default has the same scale, plate width
    /// and number of tracks as, grouped by what they are the default for.
    /// </summary>
    public static IReadOnlyList<IReadOnlyList<EndProfile>> Conflicts(IEnumerable<EndProfile> profiles)
    {
        ArgumentNullException.ThrowIfNull(profiles);
        return [.. profiles
            .Where(p => p.IsDefault)
            .Select(p => (Profile: p, Key: Key(p)))
            .Where(p => p.Key is not null)
            .GroupBy(p => p.Key! with { Scale = p.Key!.Scale.ToUpperInvariant() })
            .Where(g => g.Count() > 1)
            .Select(g => (IReadOnlyList<EndProfile>)[.. g.Select(p => p.Profile)])];
    }

    /// <summary>
    /// The one of <paramref name="profiles"/> to choose: the only one, or else the only default among them; null when
    /// there are none, or several and not exactly one of them is a default.
    /// </summary>
    public static EndProfile? Choose(IEnumerable<EndProfile> profiles)
    {
        ArgumentNullException.ThrowIfNull(profiles);
        var distinct = profiles.DistinctBy(p => p.Id).ToList();
        if (distinct.Count == 1) return distinct[0];
        return distinct.Where(p => p.IsDefault).ToList() is [var only] ? only : null;
    }

    private static bool Same(EndProfileDefaultKey first, EndProfileDefaultKey second) =>
        first.Width == second.Width && first.Tracks == second.Tracks && string.Equals(first.Scale, second.Scale, StringComparison.OrdinalIgnoreCase);
}
