# Release notes

## Release 1.0.0

Unreleased.

The first release of the **Tellurian.Trains.Models** packages: the shared model of the Tellurian Trains suite in five
packages with short namespaces. They are new packages, not a continuation of the Tellurian.Trains.Schedules packages,
whose history is in [RELEASENOTES-Schedules.md](RELEASENOTES-Schedules.md). The model is that of
Tellurian.Trains.Schedules 5.0.0; plan files (schema version 7) and drawing files are read and written as before.

### Packages

| Tellurian.Trains.Schedules package (5.0.0) | Tellurian.Trains.Models package (1.0.0) |
|---|---|
| `Tellurian.Trains.Schedules.Model.Layouts` | `Tellurian.Trains.Models.Layouts` |
| `Tellurian.Trains.Schedules.Model.Files` | `Tellurian.Trains.Models.Layouts` |
| `Tellurian.Trains.Schedules.Importers.Interfaces` | `Tellurian.Trains.Models.Layouts` (generic contracts), `Tellurian.Trains.Models.Timetables` (`IImportService`, `ICompaniesService`, `ITrainCategoriesService`) |
| `Tellurian.Trains.Schedules.Exporters.Interfaces` | `Tellurian.Trains.Models.Layouts` (generic contracts), `Tellurian.Trains.Models.Timetables` (`IExportService`) |
| `Tellurian.Trains.Schedules.Model.Drawings` | `Tellurian.Trains.Models.Drawings` |
| `Tellurian.Trains.Schedules.Model.Geometry` | `Tellurian.Trains.Models.Drawings` |
| `Tellurian.Trains.Schedules.Importers.Drawing` | `Tellurian.Trains.Models.Drawings` |
| `Tellurian.Trains.Schedules.Exporters.Drawing` | `Tellurian.Trains.Models.Drawings` |
| `Tellurian.Trains.Schedules.Model` | `Tellurian.Trains.Models.Timetables` |
| `Tellurian.Trains.Schedules.Exporters.Services` | `Tellurian.Trains.Models.Timetables` |
| `Tellurian.Trains.Schedules.Importers.Services` | `Tellurian.Trains.Models.Timetables` (JSON and CSV services), `Tellurian.Trains.Models.Drawings` (hall-plan layout importer) |
| `Tellurian.Trains.Schedules.Importers.Xpln` | `Tellurian.Trains.Models.Timetables.Xpln` |
| `Tellurian.Trains.Schedules.Model.Databases` | `Tellurian.Trains.Models.Timetables.Database` |
| `Tellurian.Trains.Schedules.Importers.Access` | Dropped |
| `Tellurian.Trains.Schedules.Planning`, `.Planning.Components` | Moved to the `Tellurian.Trains.Planning` repository |

### Namespaces

| Tellurian.Trains.Schedules namespace | Tellurian.Trains.Models namespace |
|---|---|
| `Tellurian.Trains.Schedules.Model.Layouts` (in Model.Layouts) | `Tellurian.Trains.Models.Layouts` |
| `Tellurian.Trains.Schedules.Model.Files` | `Tellurian.Trains.Models.Layouts.Json` |
| `Tellurian.Trains.Schedules.Model` (`Message`, `Severity`) | `Tellurian.Trains.Models.Layouts` |
| `Tellurian.Trains.Schedules.Importers.Interfaces`, `.Exporters.Interfaces` | `Tellurian.Trains.Models.Layouts` (`IImporter<T>`, `ILayoutImporter`, `ImportResult<T>`, `IExporter<T>`, `ExportOptions`, `ExportResult<T>`), `Tellurian.Trains.Models.Timetables` (`IImportService`, `IExportService`, `ICompaniesService`, `ITrainCategoriesService`) |
| `Tellurian.Trains.Schedules.Model.Drawings` and its sub-namespaces (`.AutoDraw`, `.Catalogues`, `.EndProfiles`, `.Halls`, `.Measures`, `.Modules`, `.Tracks`) | `Tellurian.Trains.Models.Drawings` |
| `Tellurian.Trains.Schedules.Model.Geometry` | `Tellurian.Trains.Models.Drawings.Geometry` |
| `Tellurian.Trains.Schedules.Model.Drawings.Files`, `.Importers.Drawing`, `.Exporters.Drawing` | `Tellurian.Trains.Models.Drawings.Json` |
| `Tellurian.Trains.Schedules.Model` and its sub-namespaces (`.Dispatching`, `.Duties`, `.Layouts` (in Model), `.Notes`, `.Schedules`, `.Settings`, `.Timetables`, `.Validations`) | `Tellurian.Trains.Models.Timetables` |
| `Tellurian.Trains.Schedules.Model.PlanFiles`, `.Exporters.Services`, `.Importers.Services` | `Tellurian.Trains.Models.Timetables.Json` |
| `Tellurian.Trains.Schedules.Importers.Xpln` (`.DataSetProviders`, `.Extensions`) | `Tellurian.Trains.Models.Timetables.Xpln` (`.DataSetProviders`, `.Extensions`) |
| `Tellurian.Trains.Schedules.Model.Databases` (`.Mappings`) | `Tellurian.Trains.Models.Timetables.Database` (`.Mappings`) |

### Changes

- **Five packages, one dependency direction.** Layouts depends on nothing; Drawings and Timetables depend on Layouts
  only; Timetables.Xpln and Timetables.Database depend on Timetables. Timetables no longer depends on the drawings.
- **Shared drawing views.** `Tellurian.Trains.Models.Drawings` is built with the Razor SDK and holds the read-only
  Blazor views from Module Draw in `.Components`: `ModuleView`, `HallView`, `EndProfileView` and `EndProfileSheetView`,
  with `DrawingCanvas`, the content renderers, `WorldText`, `DimensionLine`, `EmergencyExitSign` and their CSS and
  JavaScript as static web assets. Module Draw and the Module Registry use them. Module Draw's catalogue merge types
  (`StandardMerge`, `EndProfileImport` and others), its drawing value types (`Dimension`, `PathCorners`,
  `EndProfileShape` and others) and its file serialiser, schema, identity, import and revision log
  (`DrawingFileSerializer`, `DrawingFileSchema`, `DrawingIdentity`, `DrawingImport`, `DrawingRevisionLog`) moved in too.
  The package now depends on `Microsoft.AspNetCore.Components.Web`.
- **Seed data embedded.** `CompaniesFromJsonService` and `TrainCategoriesFromCsvService` read the operating companies
  and train categories embedded in the Timetables package when no path is given, instead of files next to the
  application.
- **New public members:**
  - `Station.ResolveRegionIds(catalogue)` looks up the region ids read for a station in the layout's regions.
  - `sessions.BitPattern`, the counterpart of `Sessions.FromBitPattern`.
  - `HallContent.HandlesOf`, a parameter giving the handles drawn for a selected hall item.
  - `DoorSymbols`: where a door's opening, entrance arrow, emergency exit sign and label are drawn in a hall.
- **Plan, not schedule, in the service contracts.** `IImportService.ImportScheduleAsync(name)` is
  `ImportPlanAsync(name, cancellationToken)`, `IExportService.ExportScheduleAsync(schedule)` is
  `ExportPlanAsync(plan, cancellationToken)`, `ScheduleDbContext` is `PlanDbContext` (the database schema is unchanged),
  the extension class `PlanReading` is `PlanDbContextExtensions`, `XplnImportOptions.ScheduleNameFrom` is `PlanNameFrom`
  and `IDataSetProvider.ImportSchedule` is `ImportDataSet`.
- **Lists and cancellation in the catalogue services.** `ICompaniesService.GetAllCompaniesAsync` (was
  `GetAllCompaiesAsync`) and `ITrainCategoriesService.GetAllTrainCategoriesAsync` take a `CancellationToken` and return
  `IReadOnlyList<T>`. All import and export services pass the token on to their reading and writing.
- **Spelling.** `CommonDayPatterns.Thuesday` is `Tuesday`; `DataSetConfiguration.BackgroundColorColumIndex` is
  `BackgroundColorColumnIndex`; the parameter of `IDataSetProvider.ImportDataSet` is `configuration`.
- **Sealed:** `CompaniesFromJsonService`, `EmptyCompaniesService`, `JsonExportService`, `JsonImportService`,
  `TrainCategoriesFromCsvService`, `DatabaseExportService`, `DatabaseImportService`, `PlanDbContext`,
  `DataSetConfiguration` and `WorksheetConfiguration`.
- **No longer public:** the plan file migration steps `SchemaVersion1` to `SchemaVersion7` (use
  `PlanFileMigrations.All`), `ClassNames`, `DrawnLayoutJsonConverter` and, in the XPLN importer, `StringExtensions` and
  `LayoutExtensions` (was `LayoutExtenstions`).
- **Removed:** the Microsoft Access importer; the reflection-based JSON helpers on `ImportResult<T>` (`Json()` and
  `Write()`); the Planning utilities, which moved with the Timetable Planner to its own repository.
