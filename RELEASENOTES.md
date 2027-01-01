# Release notes

## Release 1.12.1

Released 2027-01-01.

### Drawings

- **The length of a module with more than two end plates and no main path** (`ModuleRegistryDimensions.Length`) is that of the longest
  way along its drawn tracks between two end plates, and with one end plate to the farthest track end
  (`ModuleTrackPath.LongestLength`). Before, it had none.

## Release 1.12.0

Released 2026-12-31.

### Drawings

- **The dimensions the Module Registry keeps, and whether they describe the module** (`ModuleRegistryData.Dimensions`,
  `ModuleRegistryDimensions`): only a straight, a curve of one radius turning one way, or both, with at most two end plates, is
  *Regular* and has a straight, radius, angle and width. Other shapes are *Irregular*, and *Unknown* when the drawing doesn't tell;
  they have only a length.
- **The main path of a drawing without one** (`ModuleMainPath`), where its two end plates show it: a straight, a single curve, or
  both when the drawn tracks follow them.
- `ModuleMeasurement.Derive`, and so `ModuleRegistryData.From`, no longer throws when a side doesn't meet its end plate: only the
  width is left out.

## Release 1.11.1

Released 2026-12-30.

### Drawings

- **A curved module can be opened again after its sections were cut anew.** Its outline then ends with an arc, which doesn't end
  exactly where the outline starts when it is worked out from the rounded numbers of a file, and `ModuleView` failed with "A closed
  path must end where it starts". The segments of a `SegmentPath` now meet within `Tolerance.Written` (0.01 mm). Files already
  saved open without changes.

## Release 1.11.0

Released 2026-12-28.

### Layouts

- **How the tracks of a location are joined** (`Layout.TrackPlans`, `TrackPlan`): the points, the track between them, which
  ways a train can run where tracks meet, slips included, and which track leaves towards which neighbour.
  `plan.IsReachable(trackId, neighbourId)` tells whether a train can run between a station track and a line without turning
  back, `PathBetween` the way there, and `IsThrough` whether it can run through on a track. It is null where the drawing
  doesn't tell. Written as `trackPlans` in plan files; no new schema version, and older readers keep it unread.
- `LayoutUpdate` takes the track plans of a newer revision, with the ids of the current layout.

### Drawings

- `content.ToLayout()` makes the track plans from the drawn tracks, for each location that is one module. Layout drawing files are
  unchanged: the track plans are worked out when a file is read.
- **Stretches are measured also where modules have no main path**: along the drawn tracks, from halfway through each location. Before,
  a stretch to a station drawn without a main path had no distance.

### Timetables

- `TopologyPlace.TrackPlan`, and `topology.IsReachable(track, lineTrack)` and `topology.PathBetween(track, lineTrack)` between a station
  track and a track of a line.
- **Track that leads to station tracks is a section** (`TrackLeadSection`), which can be reserved for a train. **Breaking** for code that
  switches over every kind of `TrackSection`: there is one more.

## Release 1.10.1

Released 2026-12-28.

### Drawings

- **Who brings a module** (`PlacedModule.ResponsiblePerson`): the name of the person who brings a module to the meeting and
  is responsible for it there, always a person and not necessarily an owner. `placed.WithResponsiblePerson(name)` gives a
  changed copy.
- In layout drawing files it is written as `responsiblePerson` on a placed module, only when known. No new schema version.

## Release 1.10.0

Released 2026-12-28.

### Drawings

- **Module groups in a layout drawing** (`LayoutDrawingContent.ModuleGroups`, `ModuleGroup`): modules that follow each other
  in a line and belong together under a name, e.g. those of a station, which an editor moves as one piece. `layout.Add(group)`
  gives a group its id, and `FindModuleGroup` and `ModuleGroupOf` find one. Where the modules stand doesn't depend on them.
- In layout drawing files they are written as `moduleGroups` in the layout, only when there are any. No new schema version.

## Release 1.9.2

Released 2026-12-19.

### Diagrams

- A train in a diagram tells where it comes from (`DiagramTrain.ComesFromLocationId`), so that a style can show from which
  side a train arrived at its final destination.

## Release 1.9.1

Released 2026-12-19.

### Timetables

- **The traffic side of a line across a border** (`TopologyLine.TrafficSide`): where the countries at its ends have
  different sides, trains keep the side of the other country until they reach the layout's default country. Before, the
  default country decided.

## Release 1.9.0

Released 2026-12-19.

### Diagrams (new package)

- **`Tellurian.Trains.Models.Diagrams`** draws the topology of a layout in different styles. A style (`IDiagramStyle`) is
  given the topology and what is on it now (`DiagramContent`: free, reserved and occupied sections, and trains with their
  delay), and gives the shapes to show (`Diagram`).
- **The print style** (`DiagramStyles.Print`): on white, in the colours of the timetable stretches, as the Timetable Planner
  draws the topology.
- **`Components.DiagramView`** shows a diagram as SVG. Its content is drawn on top, in the same coordinates.

### Timetables

- **The topology of a layout as sections** (`timetable.ToLayoutTopology()`): the places, where the planner has them, and the
  lines between them. Every station track and every track of a line is a section (`StationTrackSection`,
  `LineTrackSection`) that a train can occupy. `TopologyLine.TrackFrom` gives the track a train uses on double track.

### Layouts

- **The traffic side** (`TrafficSide`, `country.TrafficSide`): left-hand in Sweden, the United Kingdom, France, Switzerland,
  Italy and Belgium, right-hand in all other countries. Where the countries at the ends of a line differ, the layout's
  default country decides.

## Release 1.8.2

Released 2026-12-18.

### Drawings

- **Texts inside areas of any shape** (`Components.AreaLabel`): in an area that isn't a rectangle, such as an L, the text is
  put in the largest box for it that lies wholly inside the area, upright or along one of its longer sides. It is never
  larger than fits, also in a small area. **Breaking** (for a day-old API): `Fit` no longer takes the least size.
- An optional line under the text (`Fit(area, text, subtitle)`, `Title`, `Subtitle`, `SubtitleSize`), fitted with it.
- **The size of an area** (`AreaDimensions.SquareMetres`, `SquareMetresText`): no-go zones show it under their text.

## Release 1.8.1

Released 2026-12-18.

### Drawings

- **Measures of areas** (`Components.AreaDimensions`): the width and depth of a rectangular area, or the length of each
  straight side of another shape, as dimensions outside it. The locality's no-go zones show them, in metres when the host
  gives `LocalityDrawingContent.MeasureFormat`.

## Release 1.8.0

Released 2026-12-18.

### Drawings

- **Reserved areas** (`ReservedArea`, `LayoutDrawing.ReservedAreas`): areas of the locality reserved for something else at
  one meeting, e.g. another layout, with an optional label and note; written as `reservedAreas` in layout drawing files.
  Older readers ignore them.
- **Walking paths that belong to a module** (`WalkingPath.Attachment`, `WalkingPathAttachment`): along a side of a placed
  module, or through one of its duck-under areas. The centre line is still stored, so readers that don't know the
  attachment draw the path as before.
- Where such paths run, in module coordinates (`ModuleDrawingExtensionsForWalkingPaths`): `WalkingPathAlong` runs half the
  path's width outside a side, stepping out round the operator spaces of that side (`OperatorSpaceDepths`; a space drawn by
  hand belongs to the nearest side); `WalkingPathThrough` crosses a duck-under area at right angles to the track, out to
  where the paths along the sides run.
- **Texts as large as fit in their areas** (`Components.AreaLabel`): along the longer side of a rectangle, never smaller
  than the drawing's other texts. The locality's no-go zones are labelled this way.

## Release 1.7.1

Released 2026-12-17.

### Drawings

- **Tracks split at a slip** (`TrackPlanCheck`): four track ends meeting at a point marked as a single or double slip
  (`ModuleDrawing.CrossingSlips`), going straight on as two tracks through it, are no longer reported as too many tracks
  meeting. Elsewhere, and where they don't go straight on, they still are.

## Release 1.7.0

Released 2026-12-16.

### Drawings

- **The module's name on it** (`ModuleNameLabel.Text`): the name, with the designation (prefix and number, e.g.
  *SFjä 7900*) under it instead of the owners when there is a prefix; without a prefix, the title with the owners under
  it as before. A designation without a name is written alone. **Breaking:** the second line is
  `ModuleNameText.Subtitle`, no longer `Owner`, and `ModuleNameLabel.OwnerPerTitleSize` is `SubtitlePerTitleSize`.
- `ModuleNameLabel.Place` makes text smaller that would reach beyond the module's outline, as on a curve, and tells in
  `ModuleNamePlacement.IsInside` whether it is inside it. `ModuleNameLabel.TextBox` gives the corners of a line of text.
- **Routes within a module** (`ModuleTrackGraph`): the shortest way along its drawn tracks between end plates and station
  tracks (`ModuleRouteEnd`), as a train runs it, never reversing and never turning more than 45° where tracks join; null
  when there is no such route. A `ModuleRoute` has its centre line and the station tracks it runs along. Meant also for
  telling which routes within a station are possible.
- **A module without a main path is measured along its tracks** (`ModuleTrackPath`): its length and ramp gradient are
  those of the shortest route from one of its two end plates to the other. Width, angle and radius are still measured
  only from a main path. `ModuleNameLabel` centres the name on that route.
- **Straight sides of curves** (`AutoDrawParameters.CurveSides`, written as `curveSides` only when `Straight`): the long
  sides of a curve run straight between its ends instead of following it. Older readers ignore it.
- **Floating module labels in layout drawings**: `PlacedModule.LabelPlacement` (`ModuleLabelPlacement`: automatic, on the
  module or floating, written only when not automatic), `PlacedModule.LabelPosition` (the label's centre in the module's
  coordinates, written only when set), `PlacedModule.WithLabel` (a copy with the same module) and
  `LayoutDrawingSettings.LabelSize` (100 mm by default). Older readers ignore them.

## Release 1.6.2

Released 2026-12-15.

### Drawings

- `StationTrackValidation` no longer reports a track element that is part of no track of the list: a track needs track
  elements, but a track element needn't be part of a track. `StationTrackProblemCode.ElementWithoutTrack` is obsolete.

## Release 1.6.1

Released 2026-12-15.

### Drawings

- `ModuleView` writes each end's label (`ModuleExit.Label`, A, B, C …) inside the module beyond the end profile's name, so
  that the ends can be told apart where a layout drawing names them by their letters.

## Release 1.6.0

Released 2026-12-15.

### Drawings

- **Number of legs of a module** (`ModuleDrawing.NumberOfLegs`, written as `numberOfLegs` only when given) and the rules for
  it (`ModuleLegs`): a module stands on its own on three legs or more, and two modules joined to each other with fewer than
  two each can't stand (`ModuleLegs.TooFewTogether`). Where the number isn't given it is estimated (`ModuleLegs.Estimate`):
  none for a duck-under or a module shorter than 500 mm, otherwise four. Older readers ignore it.

## Release 1.5.0

Released 2026-12-15.

### Timetables

- **Topology diagram of a layout** (`TopologyDiagram`, moved from the Timetable Planner), so that the Planner and Train Dispatch
  draw the same map. `TopologyDiagram.Build(timetable)` places every operation location once (`TopologyNode`, with where its
  signature goes, `TopologyLabelSide`) and every track stretch between them (`TopologySection`, with its number of tracks and
  the colours of the timetable stretches running over it). The longest timetable stretch runs along the top row and the rest
  hang from it; a location the planner has moved (`TopologyPosition`) stays where it was put. `TopologyDiagram.Snap` gives
  where a dragged location may be dropped.

### Drawings

- A track marked as `TrackElement.IsFutureExtension` is drawn as any other track, since it is there, with a cross at its end at
  the end plate, which isn't joined to other modules (`ModuleGeometry.EndsNotJoined`). Before, all of it was dashed.

## Release 1.4.1

Released 2026-12-14.

### Drawings

- **Modules are joined with their tracks in line.** `ModuleGeometry.JoinPose` gives the middle of the tracks at an end, and
  `plan.Placement()` joins modules there rather than at the centre lines of their end profiles. A track isn't always in the
  middle of its end profile: 1F280 and 1F480 both have it 140 mm from one side. End plates can then be offset sideways.
- **How two end profiles fit is judged in that position** (`JointFitEvaluator`), so end profiles of any two widths can meet.
  *Fits*: at least two screw holes line up, the landscape matches, and the tracks have the same distance centre to centre and
  gauge. Without the landscape *FitsWithMismatch*, without the screw holes *FitsWithClamps*. The distance from the centre line
  doesn't matter any more.
- The landscape matches only when the narrower end is within the wider one. Two equal asymmetric ends turned against each
  other, each sticking out on its own side, get *FitsWithMismatch*.
- Screw holes or landscape that an end profile lacks count as not fulfilled; before, such a joint could be *Fits*.
- **Ends without end profile**: only the gauge and position of the tracks matter (`TrackAlignment`). The gauge is compared where
  both are stated, and the angle a track is drawn at isn't; `TrackAlignment.AngleTolerance` is removed.

## Release 1.4.0

Released 2026-12-12.

### Timetables

- **Vehicles need time to turn round (rule S10).** New `TrainCategory.MinimumTurnaroundMinutes` (fast-clock minutes, 0 by
  default, no minimum). The turnaround required between two trains is the longest of the two categories' minimums and,
  where the locomotive is run round, the station's loco runaround time; they are not added together.
  `plan.TurnaroundBetween(arriving, departing)` gives it as a `RequiredTurnaround` for two parts the same vehicles work,
  and `plan.TurnaroundForReturn(train)` for a return train that isn't made yet. The runaround counts where the note about
  it is given, and follows `TractionOptions.Runaround`. None is required within a train, where it continues as the next
  (`ShowContinuesAs`), for shunting tasks or between sessions.
- **Short turnarounds are reported.** New warning `ValidationErrorType.TurnaroundTooShort`, per traction unit and wagonset
  also over several schedules, and per schedule with no vehicle assigned. `ValidationSettings.ValidateTurnarounds` is
  **on by default**, so existing plans can get new warnings: a runaround takes 25 fast-clock minutes with the default
  settings.
- **Automatic schedule building leaves the turnaround.** `plan.BuildSchedulesAutomatically()` joins two trains only where
  the required turnaround is left between them, so it can make more schedules than before. Trains that are said to be
  reversible need no runaround.

### Files

- Plan files may have `minimumTurnaroundMinutes` on train categories and `validateTurnarounds` in the validation settings.
  The schema version is unchanged; files without them are read with the defaults.

## Release 1.3.1

Released 2026-12-12.

### Drawings

- **Lines without length.** A `LineSegment` may start and end at the same point, so a drawing can have two corners or
  points in the same place, e.g. while one of them is being placed; it threw an `ArgumentException` before.
  `Segment.HasLength` is false for such a line, and paths pass it over where the direction of travel matters. They are
  found by `PathDrawing.StepsWithoutLength()`, `PlateShape.SegmentsWithoutLength()` and
  `ModuleGeometry.OutlineLinesWithoutLength`, and reported as problems: by the new `LocalityDrawingValidation`
  (`WallWithoutLength`, `ObstacleSideWithoutLength`, `NoGoZoneSideWithoutLength`), by `TrackPlanCheck`
  (`LineWithoutLength`) and by `EndProfileValidation` (`EdgeSegmentWithoutLength`). Apps on an earlier version can't show a
  drawing with such a line.

## Release 1.3.0

Released 2026-12-11.

### Drawings

- **Internal end plates, and exits without an end profile.** `ModuleEndPlate.IsInternal` marks a plate that joins a
  particular other module without a standard end profile, such as the next part of a station built as several modules.
  `ModuleExit.EndProfile` is now **optional** (`CatalogueReference?`), and not written when null: an exit on an internal
  plate has none, and neither has one whose end profile isn't known yet. `exit.EndProfileFrom(lookup)` finds an exit's end
  profile, or null. `drawing.PlatesWithoutEndProfile()` leaves out internal plates and counts a plate whose exits have no
  end profile. `ModuleRegistryExit.EndProfileId` and `EndProfileName` are nullable. *Breaking for code that reads
  `exit.EndProfile.Id` without a null check.*
- **Joints checked by the tracks.** Where an exit of a joint has no end profile, or its end profile isn't in the layout
  drawing, `JointCheck.Alignment` (`TrackAlignment`) says how the tracks line up instead of `Fit`: as many tracks at both
  ends, each meeting one of the other's within the joint tolerance and running on within
  `TrackAlignment.AngleTolerance`, so a double track keeps its distance c/c and an oblique track runs on at its angle. An
  end with an end profile has its tracks; one without has the tracks drawn to its end plate (`TrackAlignment.TracksAt`).
  `JointCheck.Marker` (`JointMarker`) says how to mark every joint: by its fit, or `TracksAligned` (purple) and
  `TracksNotAligned` (red). A layout drawing's placement reports `LineProblemCode.JointTracksDoNotAlign`.
- **Gauges of drawn tracks.** `TrackElement.Gauges`, mm, one or more for a mixed-gauge track (decision 13 of
  `CrossAppReview.md`); null for the module's standard gauge. `TrackGauges` gives a scale's usual gauges after NEM 010
  (`TrackGauges.Of`, `Standard`), a track's gauges with the legacy `IsNarrowGauge` read as the scale's first narrow gauge
  (`EffectiveGauges`), `IsNarrow` and `IsMixed`. `ModuleView` draws narrow gauge in a lighter tint and mixed gauge with a
  light line along it. `drawing.Gauges(endProfiles)` includes the gauges the tracks state.
- **Track for a future extension.** `TrackElement.IsFutureExtension`: where it ends at an end plate it needs no end
  profile, `TrackPlanCheck` doesn't report it off the end profile's tracks, `ModuleGeometry.FreeTrackEnds` doesn't list
  its ends, and `ModuleView` draws it dashed.
- **`TrackNetwork.ExitAt`** gives the exit a point is at; for an exit without an end profile, within its end plate.

### Fixed

- **A module with an end profile that only touches its end plate no longer crashes `ModuleView`.** Cutting an end
  profile to its plate (`ClippedTo`) could give repeated points, e.g. a profile starting exactly at the plate's corner,
  which can't be drawn; they are left out, and a profile with nothing of any width on its plate has no outline or ground
  line there.

### Files

- Module and layout drawing files may have `gauges` and `isFutureExtension` on track elements, `isInternal` on end
  plates, and exits without `endProfile` (Module Draw's `schemas/CHANGELOG.md`, 2026-12-11). A reader older than 1.3.0
  can't read a file with an exit without an end profile.

## Release 1.2.2

Released 2026-12-10.

### Timetables

- **Running times count the station tracks.** `train.ScheduledLegMinutes(stretch, settings, standsAtStart, standsAtEnd,
  fromTrack, toTrack)` adds the time a train takes along the station tracks at both ends of a leg: the track's length
  run at the lower of the train's speed on the stretch and the track's own `SpeedLimit`, converted with the speed
  mapping and the fast clock. That time is split at the station's midpoint (`StationTrackTiming.DefaultMidpoint`,
  halfway): the part before it belongs to the leg arriving at the track, the part after it to the leg departing from
  it (`track.ArrivingShare`, `track.DepartingShare`). A track without a length adds nothing, and one without a limit of
  its own is run at the stretch speed. Each leg is rounded once, halves up, like `TrackStretchTiming.RunningMinutes`.
  The overload without tracks gives the same times as before.
- **`train.SetCategory(category)`** sets a train's category and category id together, or clears both.

## Release 1.2.1

Released 2026-12-10.

### Timetables

- **Dispatch legs know the train controllers.** `train.DispatchLegs` ends a leg at every location a train controller
  works (`timetable.IsDispatchEndpoint(location)`). A leg between two places the same person clears, the controller or
  the station dispatcher the controller sits at, is `DispatchLegKind.TrainController`: the loco driver asks for permission
  to run and reports arriving. Between a controller and another dispatcher, such as at the junction where the
  controller's line begins, the leg is `BetweenDispatchers`. `DispatchLeg.FromController` and `ToController` give the
  controller working an end, and `FromDispatcher` and `ToDispatcher` the station whose dispatcher clears it
  (`timetable.DispatchingStationOf`): for a controller, the station it sits at, or none for a desk of its own.
  Timetables without train controllers give the same legs as before.

## Release 1.2.0

Released 2026-12-10.

### Timetables

- **Train controllers (Zugleitbetrieb).** A branch line can be worked by a train controller, who sits at a manned
  station or at a desk of its own. The timetable keeps a catalogue of them (`Timetable.TrainControllers`,
  `timetable.CreateTrainController(name)`, `FindTrainController(id)`): each `TrainController` has a name, a phone number
  and optionally the manned station it sits at (`timetable.SetStation(controller, station)`, `StationOf(controller)`).
  `PhoneNumberOf(controller)` is its own number, else its station's.
- **A location worked by a train controller.** Per meeting, `LocationPlanning.TrainControllerId` says which controller
  works a location (`timetable.SetTrainController(location, controller)`, `TrainControllerOf(location)`,
  `IsWorkedByTrainController(location)`). It is allowed where a location can be controlled from a station
  (`location.CanBeWorkedByTrainController`) and then takes precedence over the layout's `ControlledBy` at the meeting.
  `LocationsWorkedBy(controller)` and `TrainControllersAt(station)` read it the other way.
- **Who dispatches a location.** Such a location is a dispatch endpoint, so `timetable.CreateDispatchStretches()` ends
  stretches there and the dispatch stretch checks (rule L3) apply on the branch; it replaces
  `layout.CreateDispatchStretches()`, which knows nothing of train controllers. `timetable.DispatcherOf(location)` gives a
  `LocationDispatcher`, a station or a train controller, and `DispatchingStationOf(location)`, `IsDispatchEndpoint` and
  `LocationsDispatchedBy(station)` take train controllers into account.
- **The loco driver phones the train controller.** At every location a train controller works, and at the station where
  the branch begins unless the controller works from there, the loco driver's notes (`call.TrainControllerNotes`, part
  of `DriverNotes`) say *Report arrival to the train controller (☎ 12).* and *Ask the train controller (☎ 12) for
  permission to run to Y.* where the train stands (an announced stop, or waiting between different arrival and
  departure times), and *Report passing and ask the train controller (☎ 12) for permission to run to Y.* where it runs
  straight through. Y is the next location of the same controller, or the next dispatch endpoint. Halts, block posts and
  shunting tasks involve the controller in nothing. The notes are in all five languages.
- **The train controller's dispatch list.** The calls the notes are about are the controller's clearances
  (`train.TrainControllerClearances`, `TrainControllerClearance`), so notes and list cannot disagree.
  `timetable.Clearances(controller, ...)` gives a desk controller's list; a controller sitting at a manned station has
  its rows on that station's list (`station.Clearances`). `HasDispatchListOfItsOwn(controller)` and
  `TrainControllersWithDispatchListOfTheirOwn` say which controllers need a list of their own.
  `TrainControllerNeighboursOf(station)` gives the desk controllers whose branch ends at a station, for the heading of its
  list.
- **Dispatch list layout.** `GeneralSettings.DispatchListLayout` chooses `TwoRows` (the default: an arrival row and a
  departure row for every train that arrives and departs) or `Compact` (one row, `ClearanceKind.ArrivalAndDeparture`,
  without the arrival time). Station and train controller lists follow it.
- **A train controller that cannot apply is a warning** (rule L6, `ValidationErrorType.TrainControllerIgnored`): a
  location that cannot be worked by a train controller, or a controller sitting at a station that is not manned, which
  then works from a desk.
- **Deleting.** A train controller can be deleted only while it works no location (`plan.MayDelete(controller)`,
  `plan.TryDelete(controller)`, which clears references that are not in force). Deleting the station a controller sits
  at leaves it at a desk (`LocationDeletionPreview.TrainControllersUnseated`); deleting a location regenerates the
  dispatch stretches with the train controllers.
- **The traction on a start label.** `StartLabel.Traction` lists the locomotives and trainsets the schedules assign to
  the train's first part on a session the train runs, front units first.

### Changed behaviour

- **Dispatch rows no longer depend on the times.** `train.ClearancesAt` and `station.Clearances` no longer give a single
  `ClearanceKind.PassThrough` row for a call with equal arrival and departure times: a call with both an arrival and a
  departure gives two rows, or one `ArrivalAndDeparture` row with `Compact`. `PassThrough` is now used only for a train
  controller's clearance of a train running straight through.
- **`DispatchNeighboursOf(station)` reads the timetable**, so locations worked by train controllers end the stretches
  it follows.

### Files

- Plan files stay schema version 7: the train controllers, `trainControllerId` on a location's planning and
  `dispatchListLayout` are new optional properties, and files without them read as before. The database keeps the train
  controllers as JSON on the timetable.

## Release 1.1.9

Released 2026-12-09.

### Layouts

- **Is a signature taken?** `layout.IsSignatureInUse(signature, except)` says whether an operation location other than
  `except` already has the signature, ignoring case and surrounding spaces. A blank signature is never in use.

### Timetables

- **Two operation locations with the same signature are an error** (`ValidationErrorType.LocationSignatureNotUnique`,
  layout scope). Locations are told apart by their signatures, so two sharing one are taken for the same location. One
  error is given for each location that repeats a signature, naming the first location that has it.
- **Set the switches back after a lockable siding.** At a location that is not a manned station and has at least one
  main track, a train stopping on a lockable track (`StationTrack.IsLockable`) gets the arrival note *After arrival, set
  the switches back to the main track.* and the departure note *After departure, set the switches back to the main
  track.* (`StationCall.RestoreSwitchesNotes`: `RestoreSwitchesAfterArrivalNote`, `RestoreSwitchesAfterDepartureNote`).
  They are for the loco driver only, so they are in `DriverNotes` and not on a station's list. A train that starts on
  the siding gets no arrival note, and one that ends there no departure note.

## Release 1.1.8

Released 2026-12-08.

### Drawings

- **Numbers in drawing files are written rounded** to four decimals (`RoundedNumberJsonConverter`, also in the point,
  pose and angle converters): a ten-thousandth of a millimetre or a degree. So `250.00000000000006` is written as `250`
  and `3719.695686662355` as `3719.6957`. The rounding is far below the tolerances drawings are compared with; numbers
  are read as before, and the file format and JSON Schemas are unchanged. An end profile read from a file is the same as
  the one in the catalogue when they differ by less than `Tolerance.Written` (0.01 mm), so an imported file written by
  this version isn't taken for an update.
- **The radius and angle of a curved module no longer cover its name.** `ModuleView` writes the note under the track,
  on the other side from the name and in the same direction, in the first gap between the tracks that holds it
  (`ModuleNameLabel.PlaceUnder`; `ModuleDimensionSet.CurveTextRotation`).

## Release 1.1.7

Released 2026-12-07.

### Drawings

- **Fixed: a layout drawing with an end profile that has a stored plate couldn't be written.** The layout block left out the
  plate's `start` and `bottom`, so reading it back, as `LayoutDrawingContent.Copy` does when the drawing is written, threw
  "The bottom must be below the upper edge". Every end profile drawn in the Module Registry has a plate. `PlateShape` now
  writes its start, segments and bottom in layout drawings as in end profile files; the file format is unchanged.

## Release 1.1.6

Released 2026-12-07.

### Drawings

- **Turntables**: `Turntable`, a new kind of track element (`"type": "turntable"` in module and hall plan files): a round
  pit with `Center`, `Diameter` and, for one with fixed places for tracks, `TrackAngles` (degrees counter-clockwise from
  the module's x axis). Tracks end on its rim at right angles; it has no routes of its own and belongs to no station
  track. `ModuleView` draws it as a circle with a short mark at each fixed place, and a track end on its rim isn't free.
  Readers before 1.1.6 can't read a file with a turntable; files without one are unchanged.
- **Slips at crossings of tracks drawn as lines**: `ModuleDrawing.CrossingSlips` (`crossingSlips` in files) marks
  crossings where two tracks drawn as polylines cross, both going on, as single slips (one slip, in the obtuse angle that
  `CrossingSlips.Toward` points into) or double slips (`IsDouble`, a slip in each obtuse angle). The tracks stay as drawn,
  and a crossing without slips is a flat crossing. `CrossingSlips.Bars(drawing)` gives the bars that show the slips,
  beside the track nearer to horizontal in each obtuse angle with a slip, and `ModuleView` draws them in the track colour;
  `CrossingSlips.ObtuseAngles` gives the two obtuse angles of a crossing. It is a list of its own, not track elements, so
  readers before 1.1.6 ignore it, and track lengths and the track plan checks are unchanged.
- **Default end profiles**: `EndProfile.IsDefault` (`isDefault` in end profile files and catalogues, written only when
  true) marks the end profile to choose when several of the same scale, plate width and number of tracks fit, such as
  when a drawing is converted. `EndProfileDefaults` gives what a profile is the default for (`Key`), the defaults that
  clash (`Conflicts`) and the one to choose (`Choose`); `CatalogueValidation.Validate(EndProfile, Catalogue)` reports
  `DefaultEndProfileInUse` when another end profile is already the default.
- **End profiles beside the end plates**: `ModuleView.ShowEndProfiles` draws each end profile beside its end plate, as
  seen from outside the module with its top towards the plate, and a rectangle with `MissingEndProfileText` beside each
  drawn end plate without one, also on the print sheet, so that a drawing can be checked with its end profiles.
  `EndProfilePlacement` works out where; `ModuleDrawing.PlatesWithoutEndProfile()` gives the plates that still need one.

## Release 1.1.5

Released 2026-12-04.

### Timetables

- **Parking tracks**: `StationTrackPlanning.IsParking` marks a station track where wagonsets and trainsets are left
  standing between trains. The new `Timetable.StationTrackPlanning` collection keeps what the planner decides for a
  track, by the location's and the track's ids, so the shared layout holds only what the track is. Read it with
  `timetable.PlanningOf(track)`, change it through `EnsurePlanningOf(track)`, and `ForgetPlanningOf(track)` removes it,
  as does forgetting the planning of a location. On a parking track the order vehicles leave in is not judged (rule L5),
  since one standing in the way of another is shunted aside; what stands there must still fit.
  `StationTrack.GetValidationErrors` has a new optional `isParking` parameter. The database export stores the
  collection as JSON on the timetable.

## Release 1.1.4

Released 2026-12-02.

### Drawings

- **The rail system is the module end's, not the end profile's** (`CrossAppReview.md` decision 22): `ModuleExit.RailSystems`
  says whether an end is wired two-rail, three-rail or both; an exit in an older file states none and takes them from its
  end profile's tracks (`EffectiveRailSystems`). `EndProfileTrack.RailSystem` and `IsTwoRailCompatible` are legacy, still
  read for that, and end profiles are compared without them; `IsTwoAndThreeRail`, `CanJoinRailsWith`,
  `EndProfileComparison.CompareTracksAtJoint` and `EndProfileTemplateParameters.RailSystem` are gone. Two ends can be
  joined when they share a rail system (`LayoutRails.CanJoin`); `LayoutRails.Allows` takes an end's rail systems, a
  two-rail layout taking ends wired for both only when `PermitsTwoRailCompatibleModules` is on.
  `JointFitEvaluator.Evaluate` takes the two ends' rail systems, `RailSystemMismatch` has the exit's, and
  `drawing.RailSystems` is the union of its exits'.
- **Zoom at the pointer, pan with Ctrl**: in `DrawingCanvas`, the mouse wheel zooms in and out at the pointer, which
  stays in place, as do a touchpad's pinch and scroll. Dragging with Ctrl held down pans, the pointer showing a hand; a
  Ctrl click without dragging still reaches the tools, e.g. to add to the selection. The middle button and Space still
  pan. Scrollbars along the right and bottom edges show where the view is and can be dragged, or clicked beside the
  thumb; they appear when the drawing (`FitArea`, else `AutoFit`) reaches beyond the view, and only once interactive.
  `ScrollbarLayout` works out the thumbs and what a drag does; the script only captures the pointer.
- **The canvas keeps its own size**: a view set for another size, e.g. fitted before the canvas was measured, gets the
  canvas's measured size, so pointer positions and zooming agree with what is shown.
- **Pan and zoom are worked out in C#**: `CanvasNavigation` decides which input pans, pinches, scrolls or zooms, and how
  far, from what the canvas's script passes on in pixels; `DrawingCanvas` applies it with `Viewport` and turns other input
  into the tools' world coordinates. The script only forwards events, cancels the browser's own scrolling and sets the
  viewBox it is given. `DrawingCanvas.ViewChanged`, `PointerDown`, `PointerMove` and `PointerUp` stay public, for tests,
  but are no longer called from script.
- **`ModuleView` keeps its view**: the same module given again, e.g. an editor's draft saved, is drawn with the view
  it has; only another module is fitted. `InitialView` shows a module in a given view, e.g. the one an editor had when
  it was closed, instead of fitting it, and keeps it when the canvas is measured or resized, until the user fits it.
- **Track plan checks**: `TrackPlanCheck.Problems` reports where three tracks meet but not as a turnout (one in, two
  out), where four or more meet, a track ending at an end plate off its end profile's track positions, and an end profile
  track with no track joined to it (`TrackPlanProblem`, `TrackPlanProblemCode`).
- **Parallel polylines and a grid from a corner**: `Polyline.Offset` gives the open polyline parallel to another at a
  distance, the moved edges meeting where they cross, so the distance is the same at a bend too, e.g. a track parallel to
  another at a centre distance. `DrawingCanvas.GridSpacing` and `GridOrigin` (also on `ModuleView`) show the grid an editor
  snaps to, from the corner its coordinates are measured from; a spacing too fine for the zoom shows the zoom's own.
- **Tracks joined anywhere on another track**: the track network treats a track end lying on another track, also between
  its points, as joined to it, as a siding drawn as a polyline branching off the main track (spec MD-6). The stub mark,
  reaching an exit and `ModuleGeometry.FreeTrackEnds` follow; two tracks crossing without an end there aren't joined.
- **Straight track from the ends**: `AutoDrawParameters.EndTrackLength`, for a module drawn without through tracks, is how
  long the straight track is that each end profile's track gets from its end plate into the module, e.g. the piece soldered
  at the end plate; the tracks drawn inside are joined to its inner end. Written only when set; null leaves it to the drawer.
  `WithGeneratedTrackList` leaves a module drawn without through tracks without a generated list of tracks: its generated
  tracks are only those straight pieces.
- **Where tracks are to be joined**: `ModuleGeometry.OpenTrackPositions` gives the end profiles' track positions that no
  drawn track joins, and `ModuleView` marks each with a short dashed stub into the module, e.g. on a station drawn
  without through tracks. `ModuleGeometry.FreeTrackEnds` gives the track ends that join no other track and aren't at an
  exit, and `ModuleView` marks each with a ring: where tracks continue.
- **Track designations and end profile names keep to sizes that fit**: in `ModuleView`, a track's designation is at most
  40 mm high, since tracks can be as close as 46 mm, and an end profile's name is never wider than the end profile on its
  plate, nor wider than 200 mm. On a long module they were drawn as large as 3 % of its length, e.g. 270 mm on 9 m.
- **Several end profiles on one end plate in auto-draw**: `AutoDrawExit.OnPlateOf` is the label of the exit whose end plate
  an exit is on, beside that exit's end profile, each at its own `PlateOffset`; null, as before, for an exit with a plate
  of its own. It is written only when set, so earlier files are unchanged.

## Release 1.1.3

Released 2026-12-02.

### Drawings

- **Rail top and centre follows the plate**: `MeasureFrame.For` with `MeasureOrigin.RailTopCentre` measures X from the
  middle of the plate as it is now, not from the stored centre line, so it stays centred after one side of the plate is
  widened. Heights are still from rail top, and a profile without a plate, or with a plate centred on the stored centre
  line, still gets `MeasureFrame.RailTopCentre`. `EndProfileSheetView` measures the same way.
- `PlateShape.Encloses(center, radius)` tells whether a circle, such as a screw hole, lies wholly within the plate.

## Release 1.1.1

Released 2026-11-30.

### Drawings

- **A standard has no gauges**: `ModuleStandard.Gauges`, `NormalGauge`, `GaugeOf`, `GaugeTolerance` and the type
  `TrackGauge` are removed, and so are the catalogue problems `GaugesMissing` and `GaugeRepeated`. Gauges are given only on
  the tracks of end profiles (`EndProfileTrack.Gauges`), where a track can have several, e.g. a mixed standard and narrow
  gauge track; a module's gauges follow from its exits' end profiles. The Module Registry has dropped the standard's
  normal and narrow gauge too. The `gauges` that earlier files have on a standard are dropped when read.
- The `normalGauge` and `narrowGauge` of a standard in a version 1 catalogue are dropped when read, no longer turned
  into a list of gauges.
- `ModuleView` no longer falls back to the standard's gauge when it places the module's name: a module whose end
  profiles can't be found gets the offset of the marker size.

## Release 1.1.0

Released 2026-11-30.

### Drawings

- **Drawn end plates**: a module drawing has end plates of its own (`ModuleDrawing.EndPlates`, `ModuleEndPlate`), drawn
  before they are given an end profile. An exit sits on a plate at an offset (`ModuleExit.PlateId`, `PlateOffset`), and a
  side can start or end at a plate (`ModuleSide.FromPlate`, `ToPlate`). An end profile can be narrower or wider than its
  plate, or off its centre: only the part on the plate is drawn, shaded and checked for fit (`PlateSpan`,
  `EndProfile.ClippedTo`, `ModuleGeometry.TracksBeyondPlate`). Auto-draw takes `PlateWidth` and `PlateOffset`.
- **Rail systems**: `EndProfileTrack.IsTwoRailCompatible` marks 2/3-rail tracks. A layout drawing states its
  `RailSystem` and whether it `PermitsTwoRailCompatibleModules` (`LayoutRails`); joint fit takes the layout's rails into
  account, and `RailSystemMismatches()` lists the exits the layout doesn't take.
- **Localities in catalogues**: `Catalogue.Localities` (`CatalogueLocality`), each with an optional locality drawing and
  filterable by country. Importing never replaces a drawing with none or with one of a lower revision. New
  `ExternalReferences.LocalityId` and `LocalityDrawing.Copy(name)`.

### Timetables

- **Wagonset coupling notes** are shorter, naming the wagonset by its number and class only, and are given only on the
  way: not where the train is made up or broken up (a shunting task is still told). The new setting
  `GeneralSettings.ShowWagonsetCouplingToLocoDrivers` (default on) leaves them out of the loco driver's timetable.

### Breaking changes

- `EndPlate` is now `EndPlate(int? Id, Pose Pose, double Width, IReadOnlyList<ModuleExit> Exits)`; `Exit` (now
  `ModuleExit?`, the first exit on the plate), `LeftCorner` and `RightCorner` are computed.
- `ModuleGeometry.EndPlates(drawing, endProfiles)` is replaced by `Plates(...)` and `AvailablePlates(...)`.
- `ModuleSide.FromExit` and `ToExit` are no longer required and are `ExitPlace?`.
- `EndProfileComparison` tells a 2/3-rail track from a plain three-rail track (`FitDifferences.RailSystem`).
- Module files stay at schema version 3, and files written before still read. But a module with a side at a plate
  without exits leaves out `fromExit`/`toExit`, and the 1.0.0 packages can't read such a file.

## Release 1.0.0

Released 2026-11-30.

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
| `Tellurian.Trains.Schedules.Importers.Services` | `Tellurian.Trains.Models.Timetables` (JSON and CSV services), `Tellurian.Trains.Models.Drawings` (layout drawing layout importer) |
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

### Locality and layout drawings

What Module Draw called a hall is a **locality drawing**, the drawing of the locality (the room) a layout is set up in,
and a hall plan is a **layout drawing** (owner's decision 2026-11-29). Every name with *Hall* or *HallPlan* is renamed;
what is in the files is not: the `kind` values `Hall` and `HallPlan`, the property `hall` of a layout drawing, the schema
versions and file names (`hall.v2.json`, `hallplan.v3.json`) and the names of their definitions stay as they were.

| Tellurian.Trains.Schedules 5.0.0 | Tellurian.Trains.Models 1.0.0 |
|---|---|
| `Hall` | `LocalityDrawing` |
| `HallPlan` | `LayoutDrawing` |
| `HallPlan.Hall` | `LayoutDrawing.Locality` (written as `hall`) |
| `DrawnLayout` | `LayoutDrawingContent` (`ToLayout()` as before) |
| `HallPlanSettings` | `LayoutDrawingSettings` |
| `HallPlanPlacement` | `LayoutPlacement` |
| `HallPlanPlacing` (`plan.Placement()`) | `LayoutDrawingExtensionsForPlacement` (`Placement()` as before) |
| `HallElementKind`, `HallElementReference` | `LocalityElementKind`, `LocalityElementReference` |
| `ModulePlacement.ToHall(…)` | `ModulePlacement.ToLocality(…)` |
| `HallPlanFile` (`IsHallPlan`, `ReadDrawnLayout`) | `LayoutDrawingFile` (`IsLayoutDrawing`, `ReadLayoutDrawingContent`; `ReadLayout` as before) |
| `DrawingFileKind.Hall`, `.HallPlan` | `DrawingFileKind.Locality`, `.Layout` |
| `DrawingFileSerializer.DeserializeHall`, `.DeserializeHallPlan` | `DeserializeLocalityDrawing`, `DeserializeLayoutDrawing` |
| `DrawingMigrations.HallToVersion2`, `.HallPlanToVersion3` | `LocalityDrawingToVersion2`, `LayoutDrawingToVersion3` |
| `HallImporter`, `HallExporter` | `LocalityDrawingImporter`, `LocalityDrawingExporter` |
| `HallPlanImporter`, `HallPlanExporter`, `HallPlanLayoutImporter` | `LayoutDrawingImporter`, `LayoutDrawingExporter`, `LayoutDrawingLayoutImporter` |
| Resource keys `ModuleDrawHall`, `ModuleDrawHallPlan` | `ModuleDrawLocalityDrawing`, `ModuleDrawLayoutDrawing` |
| `HallView` (parameter `Hall`), `HallContent` (parameter `Hall`) | `LocalityDrawingView`, `LocalityDrawingContent` (parameter `Drawing`) |
| `HallItem`, `HallItemKind`, `HallLayers` | `LocalityDrawingItem`, `LocalityDrawingItemKind`, `LocalityDrawingLayers` |
| CSS classes `hall-view`, `hl-*` | `locality-drawing-view`, `ld-*` |
| `HallPlanImport` (`plan.UpdateFromHallPlan(hallPlan)`) | `PlanExtensionsForLayoutUpdate` (`plan.UpdateFromSource(source)`) |
| `HallPlanUpdate` | `SourceUpdate` |
| `DrawingJsonContext.Hall`, `.HallPlan`, `.DrawingFileHall`, `.DrawingFileHallPlan` | `.LocalityDrawing`, `.LayoutDrawing`, `.DrawingFileLocalityDrawing`, `.DrawingFileLayoutDrawing` |

New members: `DrawingFileFormat.KindValue(kind)` and `KindOfValue(value)`, the `kind` written for each kind and back,
and `DrawingFileFormat.FormerExtension(kind)`.

**New file extensions.** Locality drawings are written as `.locality.json` and layout drawings as
`.layoutdrawing.json` (`DrawingFileFormat.Extension`, the exporters' `FileExtension`). Files named `.hall.json` or
`.hallplan.json`, and the legacy `.tdhall` and `.tdhallplan`, are still opened (`DrawingFileFormat.KindOf`); the kind is
read from the content, which is unchanged, so no schema version changes and nothing is migrated.
`DrawingFileFormat.WithCurrentExtension` replaces the former extensions too, not only the legacy ones, so a file opened
as `.hall.json` or `.hallplan.json` is saved as `.locality.json` or `.layoutdrawing.json`.

**Stored kinds read in any case.** `CamelCaseEnumConverter<TEnum>` writes the camelCase of a member's
`JsonStringEnumMemberName` when it has one, so `DrawingFileKind.Locality` and `.Layout` are stored as `"hall"` and
`"hallPlan"`, as before the rename, and reads both that name and the member's name in any case (`"hall"`, `"Hall"`,
`"locality"`, …). It is now a `JsonConverter<TEnum>` instead of a `JsonStringEnumConverter<TEnum>`.

### Screw holes and guide pins

- **Screw holes have a kind.** `ScrewHoleKind.JointBolt` (the default) or `GuidePin`, and a hole can be marked
  optional (`IsOptional`). `EndProfile.ScrewHoles` is now a `List<ScrewHole>`; the JSON properties `kind` and
  `isOptional` are not written for their defaults.
- **Guide pins replace dowels.** `EndProfile.Dowels` is obsolete: dowels in earlier files are read as guide pin holes
  and no longer written. Removed: `EndProfileItemKind.Dowel`, `EndProfileItem.Dowel`, `EndProfileLayers.Dowels` and
  `EndProfileChanges.Dowels`. `FitDifferences.Dowels` is renamed `GuidePinHoles`, and
  `EndProfileComparison.MatchCircles` is now `MatchScrewHoles`.
- **Joint fit counts only mandatory joint bolt holes.** `FitTolerances.DefaultMinimumBoltedScrewHoles` goes from 3 to
  2. Unmatched hole indexes still refer to `ScrewHoles`.
- **Views** draw guide pin holes filled grey (CSS class `guide-pin`) and optional holes dotted (class `optional`).

### Changes

- **XPLN imports no longer guess operating companies from loco names; XPLN has no companies.** An imported plan has
  no companies on its trains, vehicles or timetable. The `XplnDataImporter` constructors no longer take an
  `ICompaniesService`.
- **Trains are told apart by their external id.** Two trains that both carry an `ExternalId` are equal only when it is
  the same (ordinal comparison), so XPLN trains with the same number and category but different text, such as
  `Y200` and `Y200x`, stay two trains. Trains without an external id, as made in the planner, compare by company and
  number as before; an external id that is empty or only whitespace counts as none. An XPLN file that lists the
  same train twice (the same Object text, whatever its number) now gets a warning, and the second listing, with its
  vehicle and duty rows, is not imported, instead of the import failing with "Train with external id … not found" or
  giving the second listing's vehicles to the first.
- **The XPLN "Use loco" note works.** A train with a locomotive row gets the note "Use loco {loco}." (or "Use loco
  {loco}, classes {remark}." when the row has a remark) on its first call, for the loco driver and the station at
  departure. Before, the note was never added.
- **Five packages, one dependency direction.** Layouts depends on nothing; Drawings and Timetables depend on Layouts
  only; Timetables.Xpln and Timetables.Database depend on Timetables. Timetables no longer depends on the drawings.
- **Shared drawing views.** `Tellurian.Trains.Models.Drawings` is built with the Razor SDK and holds the read-only
  Blazor views from Module Draw in `.Components`: `ModuleView`, `LocalityDrawingView`, `EndProfileView` and `EndProfileSheetView`,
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
  - `LocalityDrawingContent.HandlesOf`, a parameter giving the handles drawn for a selected item of a locality drawing.
  - `DoorSymbols`: where a door's opening, entrance arrow, emergency exit sign and label are drawn in a locality.
- **Plan, not schedule, in the service contracts.** `IImportService.ImportScheduleAsync(name)` is
  `ImportPlanAsync(name, cancellationToken)`, `IExportService.ExportScheduleAsync(schedule)` is
  `ExportPlanAsync(plan, cancellationToken)`, `ScheduleDbContext` is `PlanDbContext` (the database schema is unchanged),
  the extension class `PlanReading` is `PlanDbContextExtensions`, `XplnImportOptions.ScheduleNameFrom` is `PlanNameFrom`
  and `IDataSetProvider.ImportSchedule` is `ImportDataSet`.
- **Lists and cancellation in the catalogue services.** `ICompaniesService.GetAllCompaniesAsync` (was
  `GetAllCompaiesAsync`) and `ITrainCategoriesService.GetAllTrainCategoriesAsync` take a `CancellationToken` and return
  `IReadOnlyList<T>`. All import and export services pass the token on to their reading and writing.
- **Names.** `TrainLengthExtensions` is `TrainCapacityExtensions`. `XlsxDataSetProvider` takes an
  `ILogger<XlsxDataSetProvider>`, as `OdsDataSetProvider` takes an `ILogger<OdsDataSetProvider>`.
- **Spelling.** `CommonDayPatterns.Thuesday` is `Tuesday`; `DataSetConfiguration.BackgroundColorColumIndex` is
  `BackgroundColorColumnIndex`; the parameter of `IDataSetProvider.ImportDataSet` is `configuration`.
- **Sealed:** `CompaniesFromJsonService`, `JsonExportService`, `JsonImportService`,
  `TrainCategoriesFromCsvService`, `DatabaseExportService`, `DatabaseImportService`, `PlanDbContext`,
  `DataSetConfiguration` and `WorksheetConfiguration`.
- **No longer public:** the plan file migration steps `SchemaVersion1` to `SchemaVersion7` (use
  `PlanFileMigrations.All`), `ClassNames`, `DrawnLayoutJsonConverter` and, in the XPLN importer, `StringExtensions` and
  `LayoutExtensions` (was `LayoutExtenstions`).
- **Removed:** `EmptyCompaniesService` (XPLN no longer needs a companies service); the Microsoft Access importer; the reflection-based JSON helpers on `ImportResult<T>` (`Json()` and
  `Write()`); the Planning utilities, which moved with the Timetable Planner to its own repository.
