# Tellurian.Trains.Models.Drawings

The drawn model railway layout: what Module Draw makes and the Module Registry shows. It builds on
`Tellurian.Trains.Models.Layouts` (the operating layout and the file envelope).

```
dotnet add package Tellurian.Trains.Models.Drawings
```

```csharp
using Tellurian.Trains.Models.Drawings;             // the drawn layout
using Tellurian.Trains.Models.Drawings.Geometry;    // 2D geometry
using Tellurian.Trains.Models.Drawings.Json;        // the drawing files
using Tellurian.Trains.Models.Drawings.Components;  // the Blazor views
```

The package is built with the Razor SDK and depends on `Microsoft.AspNetCore.Components.Web`, so the views ship in
the same package as the model.

## The drawn layout (`Tellurian.Trains.Models.Drawings`)

| Type | What it is |
|---|---|
| `Module`, `ModuleDrawing` | A module with its drawing: exits, sides, sections, track elements, labels and areas |
| `ModuleRegistryData` | Exactly what a module drawing shares with its row in the Module Registry: read and derived from a module file, and written back |
| `EndProfile`, `PlateShape` | The end of a module, its plate and its tracks with their gauges and rail system |
| `ModuleStandard`, `Catalogue` | A module standard, with its catalogue GUID, and the catalogue of standards, end profiles and overrides |
| `LocalityDrawing`, `LayoutDrawing` | The drawing of a locality, the room a layout is set up in, and a layout drawing: the layout set up in a locality, with the drawn layout, anchors, areas, paths and acknowledgements |
| `LayoutDrawingContent` | The drawn layout: the operating layout with the modules it is made of, the lines that order them, the joints, and the end profiles, standards and overrides they need. `content.ToLayout()` gives the operating layout with its stretches worked out from the lines |
| `ModuleMeasurement`, `StationTrackMeasurement` | The measures of a module and the lengths of its station tracks, from its drawing |

## Geometry (`Tellurian.Trains.Models.Drawings.Geometry`)

Pure 2D geometry for the drawings: points, vectors, angles, poses and transforms; line and arc segments and paths
built from them; projection onto paths, distances, joins, polygon offsets, areas, spatial indexing and shape
comparison.

- Units are millimetres and degrees; angles counter-clockwise from the X axis, Y up.
- Tolerances are in one place, `Tolerance`.
- No domain knowledge.

## The drawing files (`Tellurian.Trains.Models.Drawings.Json`)

`DrawingJsonContext` and `ModuleFileContent` describe the files; the importers read them, of any schema version up to
the current one, and the exporters write them at the current schema version.

| Kind | File | Importer | Exporter |
|---|---|---|---|
| End profile | `.endprofile.json` (and `.tdendprofile`) | `EndProfileImporter` | `EndProfileExporter` |
| Catalogue | `.catalogue.json` (and `.tdcatalogue`) | `CatalogueImporter` | `CatalogueExporter` |
| Locality drawing | `.locality.json` (and `.hall.json`, `.tdhall`) | `LocalityDrawingImporter` | `LocalityDrawingExporter` |
| Module | `.module.json` (and `.tdmodule`) | `ModuleImporter` | `ModuleExporter` |
| Layout drawing | `.layoutdrawing.json` (and `.hallplan.json`, `.tdhallplan`), schema version 2 and later | `LayoutDrawingImporter` | `LayoutDrawingExporter`, with the layout as `content.layout` in its own form, as `LayoutDrawingFile.ReadLayout` reads it |

Files are written with the first extension and opened with any of them; the kind is always read from the content, so a
file with any name ending in `.json` can be opened. Locality and layout drawings were written as `.hall.json` and
`.hallplan.json` before they were renamed: their `kind` in the file is still `Hall` and `HallPlan`
(`DrawingFileFormat.KindValue`), the property that holds a layout drawing's locality is still `hall`, and their schemas
are still published as `hall.vN.json` and `hallplan.vN.json`.

Each importer is an `IImporter<T>` (stream in, `ImportResult<T>` out) and also has a synchronous `Import(string json)`
for text already in memory, such as a draft in browser storage. An importer never throws because of what a file
contains: a failure's message has a `Code` (`FileErrorCode`: `InvalidJson`, `NotThisFormat`, `WrongKind`,
`NewerVersion`, `MigrationMissing`, `InvalidContent`) for the app to translate.

```csharp
var result = new EndProfileImporter().Import(json);
if (result.IsSuccess) Use(result.Item);
else Show(result.Messages);
```

`DrawingFileReader.ReadHeader(json, out var message)` reads what a file is (kind, schema version, app version) without
its content. `DrawingMigrations` holds the steps between schema versions.

Each exporter is an `IExporter<T>` (item and stream in, `ExportResult<T>` out) and also has a synchronous
`Write(item, options)` that returns the text. `ExportOptions` says the app's version for the envelope and whether the
write is a **new revision**: a save to a file counts up `Revision` and records who revised it, and when, in
`RevisionLog`; a draft kept in browser storage is written as it is. The item given is never changed: the result holds
what was written.

```csharp
var exporter = new EndProfileExporter();
var options = new ExportOptions(AppVersion: "0.10.0", IsRevision: true, RevisedBy: "Stefan");
await using var stream = File.Create($"B96{exporter.FileExtension}");
var result = await exporter.ExportAsync(profile, stream, options);
var saved = result.Item;   // revision counted up, log entry added
```

`LayoutDrawingLayoutImporter` is the `ILayoutImporter` the planner uses: it reads only the operating layout of a layout
drawing file, or of a layout block written on its own, which is the open format for a layout made by any other tool.

`DrawingFileSerializer` writes and reads every kind through these importers and exporters, with a failure to read as
a `DrawingFileException`; `DrawingIdentity` reads what a file is called without its whole content, `DrawingImport`
reads many files from a ZIP archive or a folder, `DrawingRevisionLog` works on the revision log in a file, and
`DrawingFileSchema` generates the JSON Schemas of the files from the same source-generated metadata.

## View components (`Tellurian.Trains.Models.Drawings.Components`)

Read-only Blazor views of the drawings, for any render mode: they render statically without JavaScript, and add pan
and zoom with JavaScript after the first render.

| Component | What it shows |
|---|---|
| `ModuleView` | A module in plan view, with its end plates, shading, track designations, name and, when asked, its measures |
| `LocalityDrawingView` | A locality drawing: walls, obstacles, doors with their keep-free zones and symbols, no-go zones |
| `EndProfileView` | An end profile in end view |
| `EndProfileSheetView` | An end profile with its dimensions, as printed: a plain SVG |

They are built from `DrawingCanvas` (the SVG canvas with grid, scale bar, pan and zoom), the `*Content` renderers,
`WorldText`, `DimensionLine` and `EmergencyExitSign`, with `Viewport` and the sheet layouts (`EndProfileSheet`) they
draw with. An app that uses them gets their scoped CSS and `DrawingCanvas.razor.js` as static web assets
(`_content/Tellurian.Trains.Models.Drawings/`).

```razor
@using Tellurian.Trains.Models.Drawings.Components

<ModuleView Json="@moduleJson" Layers="ModuleLayers.All | ModuleLayers.Measures" />
```
