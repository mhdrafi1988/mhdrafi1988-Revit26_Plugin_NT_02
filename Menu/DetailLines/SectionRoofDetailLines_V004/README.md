# Section Roof Detail Lines (V002)

Tool version **2.0.0** · namespace `Revit26_Plugin_Revised.SectionRoofDetailLines.V002` ·
ribbon **Rafi_Pro_Docs › Detail Lines › Section Lines ▸ Section Lines**

Lists what a set of sections shows — host model and every loaded Revit link — then traces the cut
profile of the roofs you tick and draws a line on the walls beside them, in the sections themselves.

## What V002 adds over V001

V001 (*Section Lines (classic)*, below this one on the dropdown) is unchanged and still shipped.

| | V001 | V002 |
| --- | --- | --- |
| Which sections | the active sheet's, or one open section on its own | the active sheet's, **every section in the model**, or **what is selected in the project browser** |
| Sections on no sheet | one at a time only | batched like any other, and listable on their own |
| Opens from | a sheet or a section only | any project view |
| The list | a `ListBox` with a name/detail search | a grid that sorts, filters per column, groups and remembers its layout |
| Element counts | read for every section as the window opens | read for the **ticked** sections only, so a large model opens quickly |
| After a run | one count for the whole run | a result per section, in its own row |
| Settings file | `settings.json` | `settings_v002.json`, seeded once from V001's |

## Where the sections come from

`Core/Services/SheetSectionCollector` offers four sources (`SectionSourceKind`):

| Source | What it lists | Notes |
| --- | --- | --- |
| **This sheet** (`ActiveSheet`) | the Section and Detail viewports on the active sheet | V001's behaviour, and the default when a sheet or a placed section is active. Reads the elements eagerly, since a sheet has few sections |
| **All sections in model** (`AllInModel`) | every `ViewSection` in the document, on a sheet or not | one `Viewport`-by-`ViewId` dictionary pass fills in sheet and detail number, so it stays O(n) on a large model |
| **Current selection** (`CurrentSelection`) | the sections selected in the project browser; a selected **sheet** expands to its own sections | the quick way to batch two or three sheets |
| *(fallback)* `ActiveViewOnly` | the open section, alone | what the collector falls back to; never a choice the window reopens on |

A section on no sheet has no sheet number and no detail number. Those two columns read as empty and
an em dash, and the row sits in the grid's **Not on a sheet** group.

### Include sections already placed on a sheet

A tick box above the grid. A section that is on a sheet is listed **if and only if** it is ticked.
Unticked, the grid lists only sections on no sheet — exactly the ones V001 could never batch.

- It is a **listing** switch, not a column filter: `GridQuery.Apply` applies it before every other
  filter, so a sheet filter cannot bring a placed section back into a list meant to hold only
  unplaced ones.
- The count line under the grid always reads *n section(s) listed · m on a sheet hidden*, so nothing
  disappears silently.
- It is disabled in **This sheet** mode, where every section is on the sheet by definition and
  unticking would empty the grid.
- Default **ticked**, and the choice is remembered in `GridState`.

## The two-phase read

`ModelReader` splits what V001 did in one go, because V001's eager read ran
`VisibleElementCollector.Collect` for every offered section — a host collector plus a bounding-box
test per element per loaded link. Fine for a sheet's handful; it would hang the window on a model
with three hundred.

| Phase | Method | What it does |
| --- | --- | --- |
| 1 — list | `ReadSections` | names, sheet, detail number, type, scale, crop, lock reason. No element collection, so the window opens fast at any model size. The element counts are `null`, which the grid shows as an em dash: that is *not read yet*, not *nothing there* |
| 2 — elements | `ReadElements` | fills the counts and the elements tree for the **ticked** sections only. Runs about 400 ms after a tick changes, or at once from **Read elements**. `ToolCancellation.CheckCurrent()` is in the per-section loop, so Cancel stops a long read |

**This sheet** keeps the eager read (`Read` does both phases), so the familiar flow is unchanged.

## Why the lines go in the sections, not on the sheet

A detail line in Revit belongs to one view. Opening the sheet is only how the tool finds which
sections to draw in; each line is created in its own section view, which is also where Revit will
show and print it.

## How a section's contents are read

| Source | How it is read | What that catches |
| --- | --- | --- |
| Host model | `FilteredElementCollector(doc, view.Id)` — Revit's own answer to "what is visible here" | Crop, far clip, visibility/graphics, view filters, anything hidden by hand |
| Each loaded link | The section's crop box brought into the link's coordinates, then a bounding-box test per element (`SectionFrame.MayIntersect`) | Crop and far clip — which is what decides whether a roof or wall is cut |

Revit offers no view-visibility query for a linked document, so the link test is geometric and
deliberately generous: an element the view does not in fact show may be listed, and can be unticked,
rather than a roof the user *can* see being dropped in silence. A link set to "By linked view"
instead of "By host view" is where the two differ most.

## How the cut profile is found

The view's plane — through `View.Origin`, normal `View.ViewDirection` — is both the plane the model
is cut on and the plane a detail curve has to lie in. `BooleanOperationsUtils.CutWithHalfSpace`
cuts the element's solid on it; the face that leaves coplanar with the plane is the cut, and
`Face.GetEdgesAsCurveLoops` gives its edge loops — the outer loop and any opening the section passes
through — already in the right plane, with no projection needed.

An element the plane misses produces no such face, so an element the section *shows* but does not
*cut* yields nothing and is reported as having nothing to trace.

## What is drawn

- **Roof** — the edges of the cut profile on the sides you pick: **Top**, **Bottom**, **Left**,
  **Right**, all four by default, which is the whole profile. Straight edges are trimmed to the
  crop; an arc is kept whole, since Revit does not draw the part outside the crop anyway.
- **Wall** — one vertical line per chosen face of the wall's cut profile, at that face's own
  position across the view, over the wall's own height in the section held inside the crop. Only
  for a wall whose cut profile comes within the adjacency tolerance (default 50 mm) of a ticked
  roof's. **Wall face to draw on** picks which: **Nearer the roof** (the default, and what 1.0.0
  did), **Both faces**, **Left** or **Right**.

### How a side is decided

Not by where the edge sits in the profile — that breaks on a sloped or stepped roof — but by where
the material is. For each edge, a 0.3 mm step either way perpendicular to it is projected onto the
cut face (`Face.Project` then `Face.IsInside`); whichever probe lands on the face is the solid side,
so the other way is *out*. That outward direction, resolved against the view's up and right
(`cos 45°` splits top/bottom from left/right), gives the side.

Two consequences worth knowing:

- The underside of a roof reads as **Bottom** whether the roof is flat, sloped or stepped.
- The head of an opening the section passes through also reads as **Bottom**, because that surface
  is what you see standing under it. Its sill reads as **Top**.

Where both probes agree — at a corner, or on an edge shorter than the probe — the fallback compares
the edge with the middle of the cut face, which is right for the simple profiles that is the only
place it happens.

## Scope of a run

The sections the grid lists are ticked when the window opens, capped at **10**
(`SectionRoofLinesSettings.MaxSectionsPerRun`, `GridTicks.Initial`). The cap is advisory: ticking
past it warns and runs anyway, still in one Undo step. A section owned by another user, or changed in
central since the last reload, cannot be ticked and says why in its Status chip.

A bulk tick (**Tick shown**, **Untick shown**, **Invert**, and the header check box) acts on the rows
the grid is **showing**. A row a filter hides, or one the placed-sections switch leaves out, keeps its
tick and is still drawn — V001's behaviour, kept on purpose so narrowing the list never silently drops
a section from the run.

## Search and select

Every list and picker you choose from can be searched:

| Where | How it searches | What selecting does |
| --- | --- | --- |
| **Sections** (the grid) | Search box: any text in any column, any case. Plus a filter pop-up per column — *contains* for sheet, detail number and section; a tick list for type, crop, on sheet and status; a *1 : n* range for scale | **Tick shown** / **Untick shown** / **Invert** and the header box act on the rows the grid is showing; hidden ones keep their tick and are still drawn |
| **Elements In These Sections** (middle) | Search box: source, category or type name | **Tick roofs & walls** ticks the roof and wall types the search shows |
| **Roof line style**, **Wall line style** (right) | Type in the picker: the drop-down narrows to the styles containing the text; "default" finds the view's default | Pick from the narrowed list. Text that matches no style is not kept: the picker goes back to the current choice when it closes |

The pickers are `ComboBox`es with `UI/Behaviors/FilterComboBehavior`. Each has its own
`ListCollectionView` over the one style list, so filtering one does not filter the other, and binds
`SelectedItem` to a property that ignores the `null` WPF sends while the choice is filtered out.

## The sections grid

The engine is in `Core/Grid/`, with no Revit and no WPF types in it, so the whole of it runs under
`dotnet test`:

| File | What it holds |
| --- | --- |
| `SectionRow` | one section as the grid sees it: the text of every column, and the rules behind the Status chip. The counts and run results are **nullable** — `null` is *not read yet*, `0` is *read and none* |
| `GridState` | what is remembered: the listing switch, the column filters, the scale range, the search, the sort (several columns), the grouping and the column layout. `Clear()` drops the filters, `Normalize()` repairs an older or hand-edited file |
| `GridQuery` | `Apply` (the switch, then the filters, then the sort), `Count` (the count line), `DistinctValues` (a tick-list pop-up), `ActiveFilterCount`, and a natural sort so detail number "2" comes before "10" |
| `GridTicks` | `HeaderState` (the tri-state header box), `Apply` (a bulk tick) and `Initial` (what the window opens ticked) |

Columns, in order: tick, sheet, detail number, section, type, scale, crop, on sheet, elements, status,
result. Each column's `SortMemberPath` is the logical name `GridColumns` spells, so a header and the
state that filters it cannot drift apart. Status cannot be hidden, since it carries the reason a row
is blocked.

Sorting goes through the view model, never through the `DataGrid`
(`Sorting="SectionsGrid_Sorting"` with `e.Handled = true`): the rows are filtered, sorted and grouped
in one pass, so letting the grid sort as well would put the two out of step. Grouping is the one job
left to the `ListCollectionView`, and its group descriptions are changed inside `DeferRefresh()`
*before* the rows go back in — WPF groups each item as it is added, so a grouping set afterwards
would leave the view holding rows it has not grouped.

Ticks cannot live on the row: the rows are rebuilt whenever a filter, the sort or the grouping
changes. The view model owns a `HashSet<long>` of ticked view ids, and each row reports a change back
to it; a bulk change uses `SetTickSilently` so the counts settle once rather than per row.

## Safety

- One `Transaction` inside one `TransactionGroup`, assimilated: a single Ctrl+Z undoes the whole run.
- An element whose geometry cannot be read, or that the section does not cut, is reported and
  skipped; the rest still go in.
- A cancel (Esc, or the Cancel button in the status strip) rolls the group back — no half-run is
  left in the model.
- Both entry points go through `ToolGuard.RunCommand` / `ToolGuard.RunHandler`.
- No Revit event is subscribed from the WPF thread, so nothing has to be unsubscribed on close —
  the API-context trap in CLAUDE.md's Robustness §6 does not arise here.

## Layout

```
Commands/     SectionRoofDetailLinesCommand.cs   entry point, view checks, opens the window
Core/Grid/    SectionRow, GridState, GridQuery, GridTicks   the grid engine, Revit-free
Core/Models/  Enums, ElementKey/TypeKey, SectionRoofLinesSettings, SectionSnapshot
Core/Services SectionFrame          the view's plane and visible box
              SheetSectionCollector which sections a run covers, from any of the four sources
              VisibleElementCollector host + linked elements a section shows
              CutProfileService     solids, and the profile the plane cuts through them
              SectionLineBuilder    roof curves and wall-face lines
              SectionDetailLineWriter detail curves, line styles, duplicate skip
              ModelReader           ReadSections / ReadElements — the two-phase read
Core/Run/     SectionLineRunner     the transaction, per-section orchestration, the report
Infrastructure SectionRoofLinesHandler  the one ExternalEvent
UI/           ViewModel_SectionRoofDetailLines (+ .Grid, .Run), tree nodes, row, LineStyleOption,
              converters, Behaviors/FilterComboBehavior (type-to-filter pickers), window
```

## Settings

`%AppData%\Revit26_Plugin_Revised\SectionRoofDetailLines\settings_v002.json` — its own file in the
folder V001 uses, so the two versions can be run side by side without overwriting each other's
choices. On first run V002 reads V001's `settings.json` to seed itself, and never writes to it.

`Version` says which schema the file holds: 1 = tool 1.0.0, 2 = the per-side roof choices and
`WallFace`, 3 = `SectionSource` and `Grid`. A fresh instance reads as **0**, which is the sentinel
that tells the command there is no V002 file yet; `Normalize()` raises it to 3, migrates an older
file and brings any out-of-range or missing value back to a usable default, so a hand-edited file
never stops the tool from opening. Every new option defaults to V001's behaviour.

## Tests

`dotnet test Tests/SectionRoofDetailLinesV002.Tests` — 74 tests over the Revit-free Core: the grid
filters and sort, the natural sort, the placed-sections switch and its hidden count, `GridTicks`, the
row's status rules and the settings migration.

## UI preview

`Claude/Previews/SectionRoofDetailLines_V002_Window.html`
