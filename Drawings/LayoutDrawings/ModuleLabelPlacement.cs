namespace Tellurian.Trains.Models.Drawings;

/// <summary>How a placed module's name is written in a layout drawing (HP-9).</summary>
public enum ModuleLabelPlacement
{
    /// <summary>On the module when it can be read there, else in a floating label beside it.</summary>
    Automatic,
    /// <summary>On the module, also when it is small.</summary>
    OnModule,
    /// <summary>In a floating label: a frame with the name, and a line from it to the module.</summary>
    Floating,
}
