using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Tellurian.Trains.Models.Timetables.Database.Mappings;

/// <summary>The value converters shared by the mappings.</summary>
internal static class Conversions
{
    /// <summary>
    /// A <see cref="Tellurian.Trains.Models.Timetables.Time"/> is a value object wrapping a <see cref="TimeSpan"/>, kept as its ticks. EF Core applies
    /// it to <c>Time?</c> too, such as the overridden times of a driver duty.
    /// </summary>
    public static readonly ValueConverter<Time, long> Time = new(
        v => v.Value.Ticks,
        v => Tellurian.Trains.Models.Timetables.Time.FromTimeSpan(TimeSpan.FromTicks(v)));

    /// <summary>The sessions a train, assignment or duty runs on, kept as their bit pattern.</summary>
    public static readonly ValueConverter<Sessions, int> Sessions = new(
        v => BitPatternOf(v),
        v => FromBitPattern(v));

    /// <summary>
    /// The timetable's session catalogue: a small list of bit patterns referred to by value only, kept as one
    /// comma-separated column.
    /// </summary>
    public static readonly ValueConverter<IList<Sessions>, string> SessionsCatalogue = new(
        v => string.Join(',', v.Select(s => BitPatternOf(s))),
        v => ParseSessionsCatalogue(v));

    /// <summary>The comparer the session catalogue needs, as a mutable collection.</summary>
    public static readonly ValueComparer<IList<Sessions>> SessionsCatalogueComparer = new(
        (a, b) => (a == null && b == null) || (a != null && b != null && a.SequenceEqual(b)),
        v => v.Aggregate(0, (acc, s) => HashCode.Combine(acc, BitPatternOf(s))),
        v => v.ToList());

    private static IList<Sessions> ParseSessionsCatalogue(string value) =>
        string.IsNullOrEmpty(value)
            ? []
            : [.. value.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(s => FromBitPattern(int.Parse(s, System.Globalization.CultureInfo.InvariantCulture)))];

    // Extension members can't stand in the expression trees of a value converter, so they are called from here.
    private static int BitPatternOf(Tellurian.Trains.Models.Timetables.Sessions sessions) => sessions.BitPattern;

    private static Tellurian.Trains.Models.Timetables.Sessions FromBitPattern(int bitPattern) =>
        Tellurian.Trains.Models.Timetables.Sessions.FromBitPattern(bitPattern);
}
