# Tellurian.Trains.Models.Diagrams

Draws the topology of a model railway layout (`LayoutTopology` in `Tellurian.Trains.Models.Timetables`) in different styles.
The Timetable Planner draws and prints plans with it, and Tellurian Dispatch shows where the trains are.

```
dotnet add package Tellurian.Trains.Models.Diagrams
```

```csharp
using Tellurian.Trains.Models.Diagrams;             // styles and drawn diagrams
using Tellurian.Trains.Models.Diagrams.Components;  // the Blazor view
```

```razor
<DiagramView Diagram="DiagramStyles.Print.Draw(timetable.ToLayoutTopology(), DiagramContent.Empty)" />
```

| Type | What it is |
|---|---|
| `IDiagramStyle` | Draws a topology: it decides how places, lines, names and trains look. Implement it to add a style |
| `DiagramStyles.Print` | The plan on white: places as circles with their signatures, lines in the colours of the timetable stretches. No trains or states |
| `DiagramContent` | What is shown on the topology now: the `SectionState` of sections (free, reserved or occupied) and each `DiagramTrain` |
| `Diagram` | A drawn diagram: its frame, background and `DiagramShape`s (line, circle, rectangle and text), independent of what shows it |
| `DiagramView` | Shows a `Diagram` as SVG. Its content is drawn on top, in the same coordinates |

Styles are ordinary classes, with no reflection, so the package works with trimming and AOT.
