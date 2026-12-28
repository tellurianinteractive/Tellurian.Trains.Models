# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project overview

Tellurian.Trains.Models (formerly Tellurian.Trains.Schedules) is a .NET 11.0 solution that holds the shared model of the Tellurian Trains suite: the operating layout, the drawn layout with its read-only Blazor views, the timetable plan, and reading and writing them in every format (plan and drawing files, XPLN spreadsheets, relational databases through Entity Framework Core). It publishes six NuGet packages, all with the one version in `Directory.Build.props`:

| Package (folder) | Namespaces | Depends on |
|---|---|---|
| `Tellurian.Trains.Models.Layouts` (`Layouts/`) | root, `.Json` | nothing |
| `Tellurian.Trains.Models.Drawings` (`Drawings/`, Razor SDK) | root, `.Components`, `.Geometry`, `.Json` | Layouts |
| `Tellurian.Trains.Models.Timetables` (`Timetables/`) | root, `.Json` | Layouts |
| `Tellurian.Trains.Models.Timetables.Xpln` (`Timetables.Xpln/`) | root, `.DataSetProviders`, `.Extensions` | Timetables |
| `Tellurian.Trains.Models.Timetables.Database` (`Timetables.Database/`) | root, `.Mappings` | Timetables |
| `Tellurian.Trains.Models.Diagrams` (`Diagrams/`, Razor SDK) | root, `.Components` | Timetables |

`AssemblyName` and `RootNamespace` are `Tellurian.Trains.Models.$(MSBuildProjectName)`. Folders inside a project only group files: Drawings and Timetables each have one flat root namespace (`IDE0130` is suppressed there), plus the sub-namespaces listed above.

The Timetable Planner is in its own repository, `Tellurian.Trains.Planning`, and uses these packages. The Drawing repository (Module Draw) publishes nothing; it uses `Tellurian.Trains.Models.Drawings`.

## Build commands

```bash
# Build the solution
dotnet build Tellurian.Trains.Models.slnx

# Build release (also packs, GeneratePackageOnBuild; Directory.Build.targets copies the packages to the local feed)
dotnet build Tellurian.Trains.Models.slnx --configuration Release

# Run one test project (Microsoft.Testing.Platform; a wrong path gives "Zero tests ran", exit code 5)
dotnet test Timetables.Tests/Timetables.Tests.csproj

# Run specific tests by name (the filter goes after --)
dotnet test Timetables.Tests/Timetables.Tests.csproj -- --filter "FullyQualifiedName~TrainTests"

# Pack for NuGet
dotnet pack Tellurian.Trains.Models.slnx --configuration Release --output ./nupkgs
```

Test projects: `Layouts.Tests`, `Drawings.Tests`, `Timetables.Tests`, `Timetables.Xpln.Tests`, `Timetables.Database.Tests` (SQLite, so it runs on Linux too) and `Diagrams.Tests`.

## Architecture

### Role in the suite (owner's decision 2026-11-20)

This repository holds the complete model of the Tellurian Trains suite, in three layers: **Layouts** (`Tellurian.Trains.Models.Layouts`, with the drawn layout in `Tellurian.Trains.Models.Drawings`: what Module Draw makes), **Timetables** (`Tellurian.Trains.Models.Timetables`, what the planner adds) and **Dispatching** (what Dispatch adds; not here yet). Module Draw, the Timetable Planner and Tellurian Dispatch use these models and add only app-specific functionality and user interface; the Module Registry keeps its own model and is extended later from the gaps. JSON import/export must use source-generated serialisation (`JsonSerializerContext`, `[JsonSerializable]`, `[JsonPolymorphic]`/`[JsonDerivedType]`), never reflection, for AOT. All reading and writing of data in every format (importers, and exporters still to be added) and all serialisation code belong here, so files, databases and API calls share one implementation. When an app needs something the model lacks, extend the model here instead of adding types or mapping code in the app. Background: `Documentation/CrossAppReview.md` (section 0 and the cross-app findings), `Documentation/ModelHarmonisation.md` (decisions and progress), `Documentation/OperationLocations.md`.

```
Layouts/              → The operating layout: Layout, OperationLocation (closed hierarchy), StationTrack, TrackStretch (with what
                        was measured), StretchLine, LayoutModule (a module without its drawing), LayoutComparison/LayoutUpdate;
                        Message and Severity; the contracts IImporter<T> (ILayoutImporter is IImporter<Layout>), ImportResult<T>,
                        IExporter<T>, ExportOptions, ExportResult<T>.
                        .Json: the file envelope and the chain of migrations (FileEnvelope, FileKind, FileMigration,
                        FileFormatException). No dependencies
    ↑
    ├─ Drawings/      → The drawn layout (ModelSurfaceAnalysis.md 5): Module with ModuleDrawing, end profiles, catalogues,
    │                   LocalityDrawing and LayoutDrawing, measures, tracks, lines, LayoutDrawingContent (content.ToLayout()
    │                   gives the operating layout),
    │                   ModuleRegistryData.
    │                   .Geometry: pure 2D geometry (millimetres and degrees, no domain knowledge).
    │                   .Json: reading and writing Module Draw's drawing files with their migrations (importers, exporters,
    │                   DrawingJsonContext, DrawingFileSerializer), LayoutDrawingLayoutImporter.
    │                   .Components: the shared read-only Razor views (ModuleView, LocalityDrawingView, EndProfileView,
    │                   EndProfileSheetView, DrawingCanvas), used by Module Draw and the Module Registry
    │
    └─ Timetables/    → The planning model: Plan, Timetable (settings, companies, timetable/dispatch stretches, LocationPlanning
                        and StationTrackRoute records by id), Train, StationCall, schedules, duties, notes, validation; the
                        timetable contracts IImportService, IExportService, ICompaniesService, ITrainCategoriesService.
                        .Json: plan files (PlanFile and its migrations), PlanJsonExporter, JsonExportService, JsonImportService,
                        the seed-data services. Never depends on Drawings
          ↑
          ├─ Timetables.Xpln/      → XPLN ODS/XLSX importer
          ├─ Timetables.Database/  → Entity Framework Core support (PlanDbContext, DatabaseExportService, DatabaseImportService)
          └─ Diagrams/             → Draws the LayoutTopology in a style (IDiagramStyle; the print style here, EBICOS 900 in
                                     Dispatch) as shapes (Diagram), shown as SVG by Components/DiagramView
```

### Key patterns

- **Rich results**: `ImportResult<T>` and `ExportResult<T>` carry success or failure with messages
- **Two-phase validation**: first referential integrity, then scheduling conflicts (see `Documentation/Validation.md`)
- **Provider pattern**: `IDataSetProvider` abstracts spreadsheet formats (`OdsDataSetProvider`, `XlsxDataSetProvider`)
- **Multi-language messages**: English, German, Danish, Norwegian and Swedish via .resx resources
- **Severity levels**: None, Information, Warning, Error, System

### Core domain types (in Timetables/)

- `Plan` - The whole plan: the timetable, scheduled objects (vehicles), schedules, driver duties, participants and vehicle contributions
- `Timetable` - The trains on a layout, with the planner's settings (`PlanSettings`), companies, train categories and stretches
- `Train` / `TrainPart` / `ScheduledTrainPart` - A train with its station calls, and the parts of it that schedules and duties work
- `StationCall` - A call at a station track with arrival and departure times; `IsStop` decides whether the train stops
- `Schedule` / `ScheduledObject` - A vehicle's schedule (turnus) of train parts, and the vehicle that works it
- `DriverDuty` - A loco driver's duty of train parts
- `ValidationSettings` - Configurable validation parameters (`PlanSettings.Validation`)

The layout types (`Layout`, `OperationLocation` with `Station`, `SignalControlledLocation`, `IndustrialArea` and `OtherLocation`, `StationTrack`, `TrackStretch`) are in Layouts; `DispatchStretch` and `TimetableStretch` are in Timetables.

### XPLN importer (in Timetables.Xpln/)

- `XplnDataImporter` - Main import orchestrator; `XplnImportOptions` gives the language and country of a file
- `DataSetProviders/` - Spreadsheet reading abstraction
- `Extensions/` - Data transformation logic (LayoutExtensions, StringExtensions, XplnTrainExtensions, VehicleExtensions)

The XPLN import exists mostly to give realistic test data: change it only when asked.

## Testing

Test projects use MSTest.Sdk (version in `global.json`) with the Microsoft.Testing.Platform runner (parallel execution enabled). Test data includes real-world XPLN files with intentional data integrity issues to demonstrate validation.

## CI/CD

Single workflow (`.github/workflows/publish.yml`; the file name is part of the nuget.org Trusted Publishing policy: owner `tellurian`, repository `tellurianinteractive/Tellurian.Trains.Models`, workflow `publish.yml`, environment `nuget`, so never rename it). The .NET SDK comes from `global.json`. Two jobs:

1. **test** - Every push to any branch, every pull request and every manual run: builds the solution in Release and runs all six test projects
2. **publish** - Only on a push to `master` (or a manual run on `master`), after the tests pass, and only when nuget.org has no `Tellurian.Trains.Models.Layouts` with the `<Version>` in `Directory.Build.props` yet (a manual run publishes the packages still missing): packs the six packages and pushes them to NuGet.org with Trusted Publishing

To release, bump `<Version>` in `Directory.Build.props` and push to `master`. No tags are pushed by hand.

## Language & framework

- C# with nullable reference types enabled
- Implicit usings enabled
- SourceLink GitHub integration for debugging
- A local Release build copies the packages to the local feed, `C:\NuGets` on Windows and `~/NuGets` on a Mac (`Directory.Build.targets`)

## Local NuGet development

This repo produces NuGet packages consumed by other Tellurian.Trains projects. During active development, iterate through the local feed (`C:\NuGets` on Windows, `~/NuGets` on a Mac) instead of publishing every experimental version to nuget.org.

- Only bump version once from the one published NuGet, for subsequent interations overwrite same version: bump `<Version>` in `Directory.Build.props` (patch), `dotnet pack`, push to the local feed. Do NOT edit `RELEASENOTES.md`.
- At publication: consolidate iterations into one `RELEASENOTES.md` entry, decide patch/minor/major, push to nuget.org.
- CI runners don't have the local feed — a consumer pinned to a local-only version cannot ship (NU1101). Intended safety net.

Full workflow: user-level `local-nuget-development` skill.

## Code review

Reviews and the definition of done follow the user-level `tellurian-review` skill, the strict baseline common to all Tellurian.Trains repos. Rules in this file add to it; where they contradict it, raise the conflict.
