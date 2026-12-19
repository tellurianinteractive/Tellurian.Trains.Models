namespace Tellurian.Trains.Models.Timetables;

/// <summary>
/// The track of a layout as places and the lines between them, made of <see cref="TrackSection">sections</see> that
/// trains occupy. It says where each place is, but not how anything is drawn: sizes, colours and texts are the drawing's.
/// </summary>
/// <param name="Places">The places the track reaches, each once.</param>
/// <param name="Lines">The lines between neighbouring places, each once.</param>
public sealed record LayoutTopology(IReadOnlyList<TopologyPlace> Places, IReadOnlyList<TopologyLine> Lines)
{
    /// <summary>Every section: the tracks of the places, then those of the lines.</summary>
    public IEnumerable<TrackSection> Sections =>
        [.. Places.SelectMany(place => place.Tracks), .. Lines.SelectMany(line => line.Tracks)];

    /// <summary>The place of a location, or <see langword="null"/> when no track reaches it.</summary>
    /// <param name="locationId">The <see cref="OperationLocation.Id"/> of the location.</param>
    public TopologyPlace? PlaceOf(int locationId) => Places.FirstOrDefault(place => place.LocationId == locationId);

    /// <summary>The line between two neighbouring locations, or <see langword="null"/> when none joins them.</summary>
    /// <param name="locationId">The id of one of the locations.</param>
    /// <param name="otherLocationId">The id of the other location.</param>
    public TopologyLine? LineBetween(int locationId, int otherLocationId) =>
        Lines.FirstOrDefault(line => line.Joins(locationId, otherLocationId));
}
