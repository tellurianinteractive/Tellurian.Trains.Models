# Tellurian.Trains.Models.Layouts

The operating model of a model railway layout: **operation locations**, their **tracks** and the **stretches** between
them, with what a layout drawing's modules measured. It is what the planner and Dispatch take, and what Module Draw and the
Module Registry share with them. It also holds what every other Tellurian.Trains.Models package builds on: messages,
the envelope and migrations of the Tellurian Trains files, and the contracts for reading and writing a format. It has
no dependencies.

```
dotnet add package Tellurian.Trains.Models.Layouts
```

```csharp
using Tellurian.Trains.Models.Layouts;
using Tellurian.Trains.Models.Layouts.Json;   // the file envelope
```

The drawn layout (modules with their drawings, end profiles, locality drawings, layout drawings and the drawing
files) is in `Tellurian.Trains.Models.Drawings`; a layout drawing gives a `Layout` with `layoutDrawing.Layout.ToLayout()`. The planner's own data
(settings, companies, timetable and dispatch stretches, and what it decides for each location and track) is in
`Tellurian.Trains.Models.Timetables`.

## The operating layout

| Type | What it is |
|---|---|
| `OperationLocation` | A closed class: `Station`, `SignalControlledLocation`, `IndustrialArea` or `OtherLocation`, each with only what its kind can have: name, signature, country, tracks, what can be exchanged, manned, controlled by, lock key, regions |
| `OperationLocationKind` | Station, SignalControlled, IndustrialArea, Other: the kind as a value (`location.Kind`), and in JSON the type discriminator `"kind"` |
| `StationTrack` | A track, as train planning sees it: designation, lengths in metres, direction, main, stub, scheduled, lockable, usage |
| `OperationLocationRules` | The rules between properties, as checks with a code per broken rule |
| `Layout` | The locations and stretches of a layout, its countries and regions, and, when made from a layout drawing, its source and revision, scale and standard, the modules without their drawings (`LayoutModule`) and the order of the locations along each line (`StretchLine`) |
| `TrackStretch` | The line between neighbouring locations: distance, tracks, speed, time, and what the layout drawing measured (`MeasuredDistance`, `MeasuredSpeed`) |
| `TrackPlan` | How the tracks of a location are joined, as its drawing has them (`Layout.TrackPlans`), and which ways trains can run: `plan.IsReachable(trackId, neighbourId)`, `plan.PathBetween(...)`, `plan.IsThrough(...)`. A location entered by hand has none |
| `LayoutComparison`, `LayoutUpdate` | The differences between a layout and a newer revision of its source, such as a layout drawing, and taking those that change only distances and speeds |
| `Scale` | A scale, from the suite's list of scales (`Scale.Scales`) |

The types are mutable classes. `Copy()` gives a deep copy of what an object owns, and `x.With(c => c.Name = "Tellby")`
a copy with a change. `Layout.JsonSerializerOptions` (source-generated) writes and reads a layout, and
`layout.RestoreReferences()` links it up after reading. A reader of older files calls
`OperationLocationJson.Normalise(node)` before deserializing. A station's region ids read from a file are looked up
with `station.ResolveRegionIds(layout.Regions)`.

## Messages

`Message` is a text with a `Severity` (None, Information, Warning, Error, System) and an optional `Code` for the app to
translate: `Message.Error("File not found")`, `Message.Warning(...)`. The severity names are translated into English,
Danish, German, Norwegian and Swedish.

## Reading: `IImporter<T>` and `ImportResult<T>`

An importer reads one kind of item from a stream: a layout, a Module Draw drawing, a catalogue. An app registers the
importers it uses; `importers.For(fileName, content)` picks the first that recognises a file, and
`importers.ReadableFileExtensions()` lists what they read. An importer never throws because of what a file contains;
a failure is a failed `ImportResult<T>` whose messages may carry a `Code` for the app to translate.

```csharp
public interface IImporter<T>
{
    string ResourceKey { get; }                                     // the app's label, in every language of the app
    IReadOnlyList<string> FileExtensions { get; }
    bool CanImport(string fileName, ReadOnlySpan<byte> content);   // quick, never throws
    Task<ImportResult<T>> ImportAsync(Stream stream, string fileName, CancellationToken cancellationToken = default);
}
```

`ILayoutImporter` is the case for a `Layout`: `public interface ILayoutImporter : IImporter<Layout>;`.

`ImportResult<T>` holds the items read and the messages:

```csharp
var ok = ImportResult<Layout>.Success(layout);
var failed = ImportResult<Layout>.Failure(Message.Error("File not found"));
var checkedResult = ImportResult<Layout>.SuccessIfNoErrorMessagesOtherwiseFailure(layout, messages);

if (result.IsSuccess) Use(result.Item);
else foreach (var message in result.Messages) Console.WriteLine($"{message.Severity}: {message.Text}");
```

### Implementing a layout importer

A layout made by another tool is taken into the planner through `ILayoutImporter`. It reads a `Layout` only; the
planner makes a new plan of it, or, when the open plan was made from the same source (the same `Layout.SourceId`),
takes it in as a newer revision: distances and times at once, other changes for the planner to confirm.

```csharp
public sealed class MyLayoutImporter : ILayoutImporter
{
    // A label of the app, added in every language of the app together with the importer.
    public string ResourceKey => "MyLayoutTool";
    public IReadOnlyList<string> FileExtensions { get; } = [".mylayout"];

    // Quick, and never throws: several formats may share an extension.
    public bool CanImport(string fileName, ReadOnlySpan<byte> content) => content.StartsWith("MYLAYOUT"u8);

    public async Task<ImportResult<Layout>> ImportAsync(Stream stream, string fileName, CancellationToken cancellationToken = default)
    {
        var layout = new Layout { Name = "...", SourceId = /* the same for every revision */, SourceRevision = 1 };
        // ... locations with their tracks, stretches between them.
        return ImportResult<Layout>.Success(layout);
    }
}
```

For a revision to be compared with the layout already in a plan, keep `SourceId` the same from one revision to the
next, raise `SourceRevision`, and keep the ids (or external references) of locations that stay. Instead of writing an
importer, a tool can also write a `Layout` in the JSON of `Layout.JsonSerializerOptions` on its own in a `.json` file:
`LayoutDrawingLayoutImporter` in `Tellurian.Trains.Models.Drawings` reads it.

## Writing: `IExporter<T>` and `ExportResult<T>`

An exporter writes one kind of item to a stream in one format:

```csharp
public interface IExporter<T>
{
    string ResourceKey { get; }      // the app's label for the format, in every language of the app
    string FileExtension { get; }    // ".json", ".module.json"
    string MediaType { get; }        // "application/json"
    Task<ExportResult<T>> ExportAsync(T item, Stream destination, ExportOptions options, CancellationToken cancellationToken = default);
}
```

`ExportOptions` gives the app's version for the file's envelope, whether the write is a new **revision** (a save to a
file: the document's revision is counted up and an entry added to its log) or not (a draft in browser storage), who
revised it and when, and whether JSON is indented. An exporter doesn't throw because of what it writes: a failure is a
failed `ExportResult<T>`, with the same shape as `ImportResult<T>`: `Item` (what was written), `Messages`,
`IsSuccess` and `IsFailure`.

```csharp
var result = ExportResult<Layout>.Success(layout);
var failed = ExportResult<Layout>.Failure(Message.Error("The disk is full.") with { Code = "WriteFailed" });
```

## The file envelope (`Tellurian.Trains.Models.Layouts.Json`)

Every Tellurian Trains file is written in one envelope, and a chain of migrations brings an older file up to date.

```json
{ "format": "tellurian-plan", "schemaVersion": 7, "appVersion": "1.8.0", "plan": { ... } }
```

- `FileKind` says what a kind of file is: its format, its kind, the property that holds the content, the schema version
  written and the oldest one read, and the migration steps between them.
- `FileEnvelope` reads and writes the envelope, and runs the migrations (`FileMigration`, one step per version).
- `FileFormatException` carries what went wrong as a `FileError`, with a code in `FileErrorCode`.

Plan files (`Tellurian.Trains.Models.Timetables`) and drawing files (`Tellurian.Trains.Models.Drawings`) both use it.
