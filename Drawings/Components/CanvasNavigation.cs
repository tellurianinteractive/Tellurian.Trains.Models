namespace Tellurian.Trains.Models.Drawings.Components;

/// <summary>Modifier keys and other states sent with a canvas input event, as the script reports them.</summary>
[Flags]
public enum CanvasModifiers
{
    None = 0,
    Shift = 1,
    Ctrl = 2,
    Alt = 4,
    Meta = 8,
    /// <summary>The space bar is held down: dragging then pans.</summary>
    Space = 16,
}

/// <summary>What a pointer press or release is, as <see cref="CanvasNavigation"/> sees it.</summary>
public enum CanvasPress
{
    /// <summary>For the editor's tools.</summary>
    Tool,

    /// <summary>Part of a pan or pinch, not for the tools.</summary>
    Gesture,

    /// <summary>A press with Ctrl that pans if the pointer is dragged; still undecided.</summary>
    Undecided,

    /// <summary>A Ctrl press released without dragging: a click for the tools, e.g. to add to the selection.</summary>
    Click,
}

/// <summary>
/// The pan and zoom gestures of a <see cref="DrawingCanvas"/>, worked out from the input the script only passes on, in
/// canvas pixels. The wheel zooms in and out at the pointer, which stays in place, as does a touchpad's pinch or scroll.
/// Dragging pans with the middle button, with Space held down, with Ctrl held down (a Ctrl click without dragging stays a
/// click, which adds to the selection), and with the primary button or a finger in a read-only view; two fingers pan and
/// pinch. A press that starts no gesture is for the editor's tools.
/// </summary>
/// <param name="panWithPrimaryButton">Whether the primary button and a finger pan, as in a read-only view.</param>
public sealed class CanvasNavigation(bool panWithPrimaryButton)
{
    /// <summary>How much one pixel of wheel movement zooms, as an exponent: a notch of about 100 px zooms by about 16 %.</summary>
    public const double WheelZoomPerPixel = 0.0015;

    /// <summary>Pixels per line, for a wheel that reports lines.</summary>
    public const double LineHeight = 16;

    /// <summary>How far a Ctrl press must be dragged to pan, px; less is a click.</summary>
    public const double DragThreshold = 4;

    private const int MiddleButton = 1;
    private const int PrimaryButton = 0;

    private readonly Dictionary<long, Point> _pointers = [];
    private Point? _panFrom;
    private (double Distance, Point Center)? _pinch;
    private (long PointerId, Point At)? _undecided;

    /// <summary>Whether the primary button and a finger pan.</summary>
    public bool PanWithPrimaryButton { get; set; } = panWithPrimaryButton;

    /// <summary>Whether a pan or pinch is going on.</summary>
    public bool IsGesture => _panFrom is not null || _pinch is not null;

    /// <summary>
    /// The cursor the canvas shows: a closed hand while panning, an open hand when a drag would pan (Ctrl or Space held
    /// down, or a read-only view), and the editor's own otherwise (null).
    /// </summary>
    public string? Cursor(CanvasModifiers modifiers) =>
        IsGesture ? "grabbing"
        : _undecided is not null || modifiers.HasFlag(CanvasModifiers.Ctrl) || modifiers.HasFlag(CanvasModifiers.Space) || PanWithPrimaryButton ? "grab"
        : null;

    /// <summary>
    /// A pointer pressed at <paramref name="screen"/>: for the tools, the start of a pan or pinch, or, with Ctrl, undecided
    /// until the pointer is dragged or released. A second finger starts a pinch, ending a pan.
    /// </summary>
    public CanvasPress Down(long pointerId, Point screen, int button, string pointerType, CanvasModifiers modifiers)
    {
        _pointers[pointerId] = screen;
        if (_pointers.Count == 2)
        {
            var (a, b) = Pair();
            _pinch = (a.DistanceTo(b), Midpoint(a, b));
            _panFrom = null;
            _undecided = null;
            return CanvasPress.Gesture;
        }
        if (button == MiddleButton || modifiers.HasFlag(CanvasModifiers.Space) || (PanWithPrimaryButton && (button == PrimaryButton || pointerType == "touch")))
        {
            _panFrom = screen;
            return CanvasPress.Gesture;
        }
        if (button == PrimaryButton && modifiers.HasFlag(CanvasModifiers.Ctrl))
        {
            _undecided = (pointerId, screen);
            return CanvasPress.Undecided;
        }
        return CanvasPress.Tool;
    }

    /// <summary>
    /// A pointer moved to <paramref name="screen"/>: the view panned or pinched, or null when no gesture is going on. An
    /// undecided Ctrl press dragged far enough becomes a pan from where it was pressed.
    /// </summary>
    public Viewport? Move(long pointerId, Point screen, Viewport view)
    {
        ArgumentNullException.ThrowIfNull(view);
        if (_pointers.ContainsKey(pointerId)) _pointers[pointerId] = screen;
        if (_undecided is { } undecided && undecided.PointerId == pointerId && undecided.At.DistanceTo(screen) >= DragThreshold)
        {
            _undecided = null;
            _panFrom = undecided.At;
        }
        if (_pinch is { } pinch && _pointers.Count == 2)
        {
            var (a, b) = Pair();
            var distance = a.DistanceTo(b);
            var center = Midpoint(a, b);
            var moved = view.PanBy(center.X - pinch.Center.X, center.Y - pinch.Center.Y);
            if (pinch.Distance > 0 && distance > 0) moved = moved.ZoomAt(center, distance / pinch.Distance);
            _pinch = (distance, center);
            return moved;
        }
        if (_panFrom is { } from)
        {
            _panFrom = screen;
            return view.PanBy(screen.X - from.X, screen.Y - from.Y);
        }
        return null;
    }

    /// <summary>
    /// A pointer released: part of a pan or pinch; a Ctrl press that wasn't dragged, which is a click for the tools; or for
    /// the tools.
    /// </summary>
    public CanvasPress Up(long pointerId)
    {
        var wasGesture = IsGesture;
        var wasUndecided = _undecided?.PointerId == pointerId;
        _pointers.Remove(pointerId);
        if (wasUndecided) _undecided = null;
        if (_pointers.Count < 2) _pinch = null;
        if (_panFrom is not null && _pointers.Count == 0) _panFrom = null;
        return wasUndecided ? CanvasPress.Click : wasGesture ? CanvasPress.Gesture : CanvasPress.Tool;
    }

    /// <summary>
    /// The view after a wheel turn of <paramref name="deltaY"/> in <paramref name="deltaMode"/> (0 pixels, 1 lines, 2 pages)
    /// at <paramref name="screen"/>: zoomed in or out there, the point under the pointer staying in place. A touchpad's
    /// pinch, which browsers send as a turn with Ctrl, and its scroll zoom the same way.
    /// </summary>
    public static Viewport Wheel(Viewport view, Point screen, double deltaY, int deltaMode)
    {
        ArgumentNullException.ThrowIfNull(view);
        var unit = deltaMode switch { 1 => LineHeight, 2 => view.Height, _ => 1 };
        return deltaY == 0 ? view : view.ZoomAt(screen, Math.Exp(-deltaY * unit * WheelZoomPerPixel));
    }

    private (Point A, Point B) Pair()
    {
        var points = _pointers.Values.Take(2).ToArray();
        return (points[0], points[1]);
    }

    private static Point Midpoint(Point a, Point b) => new((a.X + b.X) / 2, (a.Y + b.Y) / 2);
}
