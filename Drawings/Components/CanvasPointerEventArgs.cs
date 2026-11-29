namespace Tellurian.Trains.Models.Drawings.Components;

/// <summary>A pointer event on the canvas, with the position in world millimetres and in canvas pixels.</summary>
public sealed record CanvasPointerEventArgs
{
    /// <summary>The position in world millimetres, Y up.</summary>
    public required Point World { get; init; }
    /// <summary>The position in canvas pixels, Y down.</summary>
    public required Point Screen { get; init; }

    /// <summary>The button that changed: 0 primary, 1 middle, 2 secondary; -1 for moves.</summary>
    public int Button { get; init; }

    /// <summary>The buttons held down, as a bit mask (1 primary, 2 secondary, 4 middle).</summary>
    public int Buttons { get; init; }

    /// <summary>True when Shift was held down.</summary>
    public bool ShiftKey { get; init; }
    /// <summary>True when Ctrl was held down.</summary>
    public bool CtrlKey { get; init; }
    /// <summary>True when Alt was held down.</summary>
    public bool AltKey { get; init; }
    /// <summary>True when the Meta key (Cmd on macOS) was held down.</summary>
    public bool MetaKey { get; init; }

    /// <summary>"mouse", "pen" or "touch".</summary>
    public string PointerType { get; init; } = "mouse";

    /// <summary>Ctrl on Windows and Linux, Cmd on macOS: adds to a selection.</summary>
    public bool IsAdditive => CtrlKey || MetaKey;
}
