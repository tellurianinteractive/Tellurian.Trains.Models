# Tellurian.Trains.Models.Timetables

The timetable plan for a model railway layout: trains with their station calls, the timetable and its settings,
operating companies and train categories, vehicle schedules (turnus), driver duties, call notes, dispatch stretches
and the validation of the plan; and reading and writing plan files. It is what the Timetable Planner makes and
Tellurian Dispatch runs. It builds on `Tellurian.Trains.Models.Layouts` and never on the drawings.

```
dotnet add package Tellurian.Trains.Models.Timetables
```

```csharp
using Tellurian.Trains.Models.Layouts;          // the operating layout, messages, results
using Tellurian.Trains.Models.Timetables;       // the plan
using Tellurian.Trains.Models.Timetables.Json;  // plan files and seed data
```

## Key types

| Type | What it is |
|---|---|
| `Plan` | The whole plan: the timetable, the scheduled objects (vehicles), their schedules, driver duties, participants and vehicle contributions |
| `Timetable` | The trains on a layout, with the planner's settings (`PlanSettings`), companies, train categories, sessions, timetable and dispatch stretches, what is decided for each location (`LocationPlanning`) and track (`StationTrackRoute`), and the train controllers |
| `Train`, `TrainCategory` | A train with its calls, category, sessions and cargo flows |
| `StationCall` | A call at a station track with arrival and departure times. `IsStop` alone decides whether the train stops; a train never stops at a `SignalControlledLocation` |
| `Sessions` | Which sessions or days something runs; `Sessions.FromBitPattern(n)` and `sessions.BitPattern` convert to the number a plan file writes |
| `TrainPart`, `ScheduledTrainPart`, `CargoFlowTrainPart` | A part of a train between two calls, as worked by a schedule or duty, or as a cargo flow |
| `ScheduledObject`, `Schedule` | A vehicle and its schedule (turnus) of train parts |
| `DriverDuty` | A loco driver's duty of train parts |
| `CallNote` and its kinds | The notes for loco drivers and stations at a call: couple, uncouple, meet, shunting, free text and more, localised |
| `DispatchStretch`, `TimetableStretch` | The stretches dispatched between two stations, and those shown in a timetable |
| `LayoutTopology` | The track of the layout as places and the lines between them (`timetable.ToLayoutTopology()`), made of the sections trains occupy: a `StationTrackSection` for each station track and a `LineTrackSection` for each track of a line. `line.TrackFrom(locationId)` is the track a train uses by the traffic side Where a place has a `TrackPlan`, `topology.IsReachable(track, lineTrack)` and `PathBetween` tell the way between them, over `TrackLeadSection`s |
| `TrainController` | A train controller (*Zugleiter*) of the meeting, who works the trains on a line of unstaffed locations by telephone (`Timetable.TrainControllers`, `LocationPlanning.TrainControllerId`) |
| `TrainControllerClearance` | A call of a train a train controller handles, and how (`train.TrainControllerClearances`): the one rule behind the loco driver's notes to phone the controller and the controller's dispatch rows |
| `ValidationSettings`, `ValidationError` | What to validate (`PlanSettings.Validation`), and a conflict found, with its location, time and trains |

`PlanFactory.CreatePlan(name, language)` makes a new plan with default settings, countries, regions, train categories
and sessions; `PlanFactory.CreatePlan(layout, language)` makes one from a layout read from a layout drawing.

## Plan files (`Tellurian.Trains.Models.Timetables.Json`)

```csharp
var plan = PlanFile.Read(json);         // any schema version up to the current one, migrated step by step
var text = PlanFile.Write(plan);        // the current schema version, in the Tellurian Trains file envelope
```

`PlanJsonExporter` is the `IExporter<Plan>` for plan files, and `JsonImportService` and `JsonExportService` are the
`IImportService` and `IExportService` for a plan file on disk. `CompaniesFromJsonService` and
`TrainCategoriesFromCsvService` (`ICompaniesService`, `ITrainCategoriesService`) read the operating companies and train
categories embedded in the package, or a file you give them.

## Validation

```csharp
var errors = plan.GetValidationErrors(plan.Timetable.Settings.Validation);
foreach (var error in errors)
{
    Console.WriteLine($"{error.Severity} {error.ErrorType}: {error.Message.Text}");
    // error.FromTrack, error.ToTrack: where; error.FromTime, error.ToTime: when; error.Trains: which trains
}
```

`IsStationConflict` and `IsStretchConflict` tell a conflict at one track from one on a stretch. The rules are described
in [Validation.md](https://github.com/tellurianinteractive/Tellurian.Trains.Models/blob/master/Documentation/Validation.md).

## Localisation

Validation messages and call notes are available in English (default), Danish, German, Norwegian and Swedish.
