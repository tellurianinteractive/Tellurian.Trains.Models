# Tellurian.Trains.Models

**The shared model of the Tellurian Trains suite: the operating and drawn model railway layout, the timetable plan,
and reading and writing them in every format.**

Module Draw, the Timetable Planner, Tellurian Dispatch and the Module Registry use these packages and add only their
own functionality and user interface. The repository was formerly Tellurian.Trains.Schedules; see
[RELEASENOTES-Schedules.md](RELEASENOTES-Schedules.md) for the history of the old packages.

## NuGet packages

All six packages share one version.

| Package | Description |
|---------|-------------|
| [Tellurian.Trains.Models.Layouts](Layouts/README.md) | The operating layout: operation locations, their tracks and the stretches between them; messages; the file envelope and migrations; the contracts for reading and writing a format (`IImporter<T>`, `IExporter<T>`). No dependencies |
| [Tellurian.Trains.Models.Drawings](Drawings/README.md) | The drawn layout: modules with their drawings, end profiles, catalogues, locality drawings and layout drawings; 2D geometry; Module Draw's drawing files; the read-only Blazor views of them |
| [Tellurian.Trains.Models.Timetables](Timetables/README.md) | The timetable plan: trains and station calls, timetable settings, companies, schedules, driver duties, call notes, validation; plan files |
| [Tellurian.Trains.Models.Timetables.Xpln](Timetables.Xpln/README.md) | Imports XPLN ODS/XLSX spreadsheets into a plan, with validation |
| [Tellurian.Trains.Models.Timetables.Database](Timetables.Database/README.md) | Entity Framework Core support: a plan written to a relational database and read back |
| [Tellurian.Trains.Models.Diagrams](Diagrams/README.md) | Draws the topology of a layout: the interface for diagram styles, the print style and the Blazor view that shows a diagram as SVG |

```
dotnet add package Tellurian.Trains.Models.Layouts
dotnet add package Tellurian.Trains.Models.Drawings
dotnet add package Tellurian.Trains.Models.Timetables
dotnet add package Tellurian.Trains.Models.Timetables.Xpln
dotnet add package Tellurian.Trains.Models.Timetables.Database
dotnet add package Tellurian.Trains.Models.Diagrams
```

```
Layouts  ←  Drawings
Layouts  ←  Timetables  ←  Timetables.Xpln
                        ←  Timetables.Database
                        ←  Diagrams
```

Timetables never depends on Drawings: a layout drawing gives a `Layout` (`layoutDrawing.Layout.ToLayout()`), and the plan
keeps only that.

## Reading and writing

| Format | Read | Write | Package |
|--------|------|-------|---------|
| Plan file (`JSON`) | `PlanFile.Read`, `JsonImportService` | `PlanFile.Write`, `PlanJsonExporter`, `JsonExportService` | Timetables |
| Drawing files (end profile, catalogue, locality drawing, module, layout drawing) | `EndProfileImporter`, `CatalogueImporter`, `LocalityDrawingImporter`, `ModuleImporter`, `LayoutDrawingImporter` | the matching exporters | Drawings |
| The operating layout of a layout drawing | `LayoutDrawingLayoutImporter` | | Drawings |
| XPLN spreadsheet (`ODS`/`XLSX`) | `XplnDataImporter` | | Timetables.Xpln |
| Relational database | `DatabaseImportService` | `DatabaseExportService` | Timetables.Database |

Every file is written in one envelope (format, kind, schema version, app version), and an older file is migrated step
by step when it is read. All `JSON` uses source-generated serialisation, so the packages work with trimming and AOT.

### XPLN
XPLN is the de facto tool within the FREMO community for creating model railway schedules. Because an XPLN file
carries no language or country, `XplnImportOptions` supplies these per import, read from a culture segment in the file
name (for example `Givskud2021.da-DK.ods`) or falling back to the current culture. See the
[Xpln README](Timetables.Xpln/README.md).

## Validation

A plan is validated in two phases:
1. **Referential integrity**: all references between objects are valid before import.
2. **Scheduling conflicts**: track occupation conflicts, single-track collisions, unrealistic train speeds,
   overlapping vehicle assignments and more.

Messages are available in English, German, Danish, Norwegian and Swedish. See
[Documentation/Validation.md](Documentation/Validation.md).

## Development

```bash
dotnet build Tellurian.Trains.Models.slnx
dotnet test Timetables.Tests/Timetables.Tests.csproj
```

The test projects are `Layouts.Tests`, `Drawings.Tests`, `Timetables.Tests`, `Timetables.Xpln.Tests`,
`Timetables.Database.Tests` and `Diagrams.Tests`.

### Line endings
This repository uses **LF** line endings for all text files. This is enforced by two
committed files, so it applies to everyone regardless of platform:

- [`.gitattributes`](.gitattributes) — normalises files to LF in the repository.
- [`.editorconfig`](.editorconfig) — tells your editor/IDE to save files with LF.

Because both agree, no conversion happens and no warnings appear. To be safe on Windows,
you can also disable Git's automatic conversion once per machine:

```bash
git config --global core.autocrlf false
```

## Related repositories

- [Tellurian.Trains.Planning](https://github.com/tellurianinteractive/Tellurian.Trains.Planning): the Timetable Planner.
- Module Draw (Tellurian.Trains.Drawing) uses Tellurian.Trains.Models.Drawings and publishes no packages.
