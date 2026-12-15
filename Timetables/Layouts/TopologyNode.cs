namespace Tellurian.Trains.Models.Timetables;

/// <summary>
/// An operation location drawn as a circle, at the one place it appears in the diagram. A location is a
/// node whatever it is to the timetable stretches running through it — a terminus, a through station, a
/// junction where three lines meet — so it is drawn once and once only, however many stretches claim it.
/// <see cref="LabelSide"/> says where its signature goes; <see cref="LabelX"/>, <see cref="LabelY"/> and
/// <see cref="LabelAnchor"/> are that decision turned into what the renderer needs, so the two cannot
/// drift apart.
/// </summary>
public sealed record TopologyNode(
    int LocationId, double X, double Y, string Signature, TopologyLabelSide LabelSide = TopologyLabelSide.Above)
{
    /// <summary>Where the signature's text is anchored horizontally.</summary>
    public double LabelX => LabelSide switch
    {
        TopologyLabelSide.Right => X + TopologyDiagram.LabelOffset,
        TopologyLabelSide.Left => X - TopologyDiagram.LabelOffset,
        _ => X,
    };

    /// <summary>The baseline the signature sits on.</summary>
    public double LabelY => LabelSide switch
    {
        TopologyLabelSide.Above => Y - TopologyDiagram.LabelRise,
        TopologyLabelSide.Below => Y + TopologyDiagram.LabelDrop,
        // Beside the circle the signature reads best level with it, which puts the baseline a third of
        // the way below its centre rather than on it.
        _ => Y + (TopologyDiagram.FontSize / 3.0),
    };

    /// <summary>The SVG text anchor that puts the signature on <see cref="LabelSide"/>.</summary>
    public string LabelAnchor => LabelSide switch
    {
        TopologyLabelSide.Right => "start",
        TopologyLabelSide.Left => "end",
        _ => "middle",
    };
}
