using Tellurian.Trains.Models.Timetables;

namespace Tellurian.Trains.Models.Diagrams;

// Colours other than the timetable stretches' are neutral, so that texts are equally legible everywhere, and track no
// timetable stretch runs over is seen as a gap in them.
internal sealed class PrintStyle : IDiagramStyle
{
    private const string Background = "#fff";
    private const string TextColor = "#223";
    private const string UncoveredColor = "#b9b9c2";
    private const double Margin = 12;
    private const double PlaceStrokeWidth = 2;
    private const int SignatureWeight = 600;

    // Parallel tracks are thinner, so that their number is read from the gap between them and not from the weight.
    private const double SingleTrackWidth = 10;
    private const double ParallelTrackWidth = 4;
    private const double TrackGap = 6.5;

    // Further timetable stretches are dashes over the line, stepped so that they don't cover each other. As parallel
    // lines they would be read as tracks.
    private const double SharedWidth = 5;
    private const double DashStep = 8;
    private const string Dashes = "5 11";

    public string Name => "Print";

    public Diagram Draw(LayoutTopology topology, DiagramContent content)
    {
        var places = topology.Places.ToDictionary(place => place.LocationId);
        return Diagram.Around(
            [
                .. topology.Lines.SelectMany(line => ShapesOf(line, places[line.FromLocationId], places[line.ToLocationId])),
                .. topology.Places.SelectMany(ShapesOf),
            ],
            Background, Margin);
    }

    private static IEnumerable<DiagramShape> ShapesOf(TopologyLine line, TopologyPlace from, TopologyPlace to)
    {
        var color = line.Colors.Count > 0 ? line.Colors[0] : UncoveredColor;
        var count = line.Tracks.Count;
        var length = Math.Max(1, double.Hypot(to.X - from.X, to.Y - from.Y));
        for (var i = 0; i < count; i++)
        {
            var offset = (i - ((count - 1) / 2.0)) * TrackGap;
            var dx = -(to.Y - from.Y) / length * offset;
            var dy = (to.X - from.X) / length * offset;
            yield return new DiagramLine(from.X + dx, from.Y + dy, to.X + dx, to.Y + dy, color, count == 1 ? SingleTrackWidth : ParallelTrackWidth)
            {
                HasRoundEnds = true,
            };
        }
        for (var i = 1; i < line.Colors.Count; i++)
        {
            yield return new DiagramLine(from.X, from.Y, to.X, to.Y, line.Colors[i], SharedWidth)
            {
                Dashes = Dashes,
                DashOffset = (i - 1) * DashStep,
            };
        }
    }

    private static IEnumerable<DiagramShape> ShapesOf(TopologyPlace place)
    {
        yield return new DiagramCircle(place.X, place.Y, TopologyDiagram.NodeRadius, Background, TextColor, PlaceStrokeWidth);
        var node = new TopologyNode(place.LocationId, place.X, place.Y, place.Signature, place.LabelSide);
        yield return new DiagramText(node.LabelX, node.LabelY, place.Signature, AnchorOf(place.LabelSide), TopologyDiagram.FontSize, TextColor)
        {
            FontWeight = SignatureWeight,
        };
    }

    private static DiagramTextAnchor AnchorOf(TopologyLabelSide side) => side switch
    {
        TopologyLabelSide.Right => DiagramTextAnchor.Start,
        TopologyLabelSide.Left => DiagramTextAnchor.End,
        _ => DiagramTextAnchor.Middle,
    };
}
