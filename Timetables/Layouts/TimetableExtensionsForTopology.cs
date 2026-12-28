namespace Tellurian.Trains.Models.Timetables;

/// <summary>Makes the <see cref="LayoutTopology"/> of a timetable's layout.</summary>
public static class TimetableExtensionsForTopology
{
    extension(Timetable timetable)
    {
        /// <summary>
        /// The topology that the plan alone gives: the places as <see cref="TopologyDiagram"/> places them, moved
        /// locations included, each with its recorded tracks, and the lines with the number of tracks of their stretches.
        /// </summary>
        public LayoutTopology ToLayoutTopology()
        {
            var diagram = TopologyDiagram.Build(timetable);
            var locations = diagram.Sections.Count == 0 ? [] : timetable.LocationsById;
            return new LayoutTopology(
                [.. diagram.Nodes.Select(node => locations[node.LocationId].ToTopologyPlace(node) with { TrackPlan = timetable.Layout.TrackPlans.FirstOrDefault(plan => plan.LocationId == node.LocationId) })],
                [.. diagram.Sections.Select(section => section.ToTopologyLine(
                    timetable.TrafficSideBetween(locations[section.FromLocationId], locations[section.ToLocationId])))]);
        }

        // A timetable stretch may name track, and so locations, that the layout no longer lists; the diagram draws it too.
        private Dictionary<int, OperationLocation> LocationsById =>
            timetable.Layout.TrackStretches
                .Concat(timetable.TimetableStretches.SelectMany(stretch => stretch.Stretches))
                .SelectMany(stretch => new[] { stretch.Start, stretch.End })
                .DistinctBy(location => location.Id)
                .ToDictionary(location => location.Id);

        // Where the two ends differ, trains keep the side of the other country until they reach the location with the
        // side of the layout's default country, as from Denmark to Lekby in Sweden at Värnamo. This holds until
        // locations can be marked as transition stations between the sides.
        private TrafficSide TrafficSideBetween(OperationLocation from, OperationLocation to)
        {
            var side = timetable.TrafficSideAt(from);
            return side == timetable.DefaultTrafficSide ? timetable.TrafficSideAt(to) : side;
        }

        private TrafficSide TrafficSideAt(OperationLocation location) =>
            location.CountryCode is { Length: > 0 } code && Country.ByCountryCode(code) is { } country
                ? country.TrafficSide
                : timetable.DefaultTrafficSide;

        private TrafficSide DefaultTrafficSide => timetable.DefaultCountry?.TrafficSide ?? TrafficSide.NotGiven;
    }

    extension(OperationLocation location)
    {
        private TopologyPlace ToTopologyPlace(TopologyNode node) =>
            new(location.Id, location.Kind, location.Name, location.Signature, node.X, node.Y,
                [.. location.Tracks
                    .OrderBy(track => track.DisplayOrder)
                    .Select(track => new StationTrackSection(location.Id, track.Id, track.Designation))])
            {
                LabelSide = node.LabelSide,
            };
    }

    extension(TopologySection section)
    {
        private TopologyLine ToTopologyLine(TrafficSide trafficSide) =>
            new(section.FromLocationId, section.ToLocationId,
                [.. Enumerable.Range(1, section.Tracks)
                    .Select(number => new LineTrackSection(section.FromLocationId, section.ToLocationId, number))],
                trafficSide, section.TimetableStretchIds, section.Colors);
    }
}
