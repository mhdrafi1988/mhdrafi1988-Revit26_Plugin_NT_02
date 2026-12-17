# Changelog

All notable changes to SloperPro. Format: [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
versions follow [Semantic Versioning](https://semver.org/) (MAJOR.MINOR.PATCH).

- **Plugin version** lives in `Revit26_Plugin_Revised.csproj` (`<Version>`).
- **Tool versions** live in `Shared/Services/ToolCatalog.cs`. Each tool has its own semantic version;
  the ribbon tooltip, the tool's window title and its error dialogs all read it from there.

Each release lists every tool whose version changed, under the plugin version.

## [8.24.0] — 2026-12-17

### Changed
- **Tool window inputs — shared styling across the suite.** Every `TextBox` and `ComboBox` in a tool
  window that still carried no style now uses the matching shared style from `Shared/SharedStyles.xaml`:
  `BoxedTextInput` for form-row inputs, `StyledTextInput` for toolbar / filter / search boxes,
  `BorderlessTextInput` for read-only log and path displays and for multi-line boxes, and
  `StandardComboBox` for every combo box. 287 controls across 74 tool windows.
  *User note:* affected inputs pick up the standard font size, 1px input border, 4px corner radius and
  blue focus ring. Inline `Margin`, `Width`, `Height` and `Padding` already on a control are unchanged,
  so layout stays as it was. Read-only log boxes keep their own background and border.
- **Roof Slope Builder (V001, V002)** — the window-level implicit `TextBox` / `ComboBox` styles are now
  `BasedOn` the shared `BoxedTextInput` / `StandardComboBox`, so those windows pick up the shared look
  while keeping their local width, margin and alignment setters.
- Twelve self-contained tool windows that did not merge `SharedStyles.xaml` now do, so the shared
  style keys resolve there: Link Version Checker V003 / V005 / V006 / V007, Roof Slope Builder V001 / V002,
  Tapered EPS Pattern 2D V001 / V002 / V004 / V005, Batch DWG Family Linker (working copy) and
  Align Spot Elevations V001.

### Fixed
- **Build** — the branch did not compile. Four `$”…”` smart-quote string delimiters in
  `RefSectionHeadPlacerViewModel.cs`, an undefined `BoundingBox` type (now `BoundingBoxXYZ`) and a
  non-public `ShaftOpening` type check (now the `OST_ShaftOpening` category check the same file already
  uses) in `ElementCollectorService.cs`, and `Autodesk.Revit.DB.Architecture.RoofBase`
  (now `Autodesk.Revit.DB.RoofBase`) in `RoofSSLNoteCommand.cs`. All pre-existing, none related to the
  styling change.

## [8.23.0] — 2026-12-16

### Changed
- **Floor Creaser (1.2.0)** — same ridge fix as Creaser Adv 12.2.0: ridge points (local Z maxima)
  now keep edges in all descent directions instead of being excluded. Detail items are placed from
  the ridge going both ways down the slope.

### Fixed
- **Base Level to Parameter (1.4.2)** — element listing now excludes categories that cannot carry
  bound parameters (cameras, etc.). Previously these appeared in the list but were skipped at
  run time with "category takes no parameters". Now they are filtered out up front.

## [8.22.1] — 2026-12-16

### Fixed
- **Schedule Export / Import (7.2.2)** — export no longer crashes with "The referenced object is
  not valid" when a schedule contains elements that have been deleted or whose creation was undone.
  Invalid elements are now skipped and reported in the export notes instead of aborting the entire
  export.

## [8.22.0] — 2026-12-15

### Changed
- **Creaser Adv (12.2.0)** — ridge points now keep edges in all descent directions instead of
  being excluded. When a crease point is a local Z maximum (ridge), detail items are placed from
  that ridge going both ways down the slope. Previously ridge points were dropped entirely and no
  creaser was placed there.

## [8.21.0] — 2026-12-14

### Added
- **Sheet Auto Rearrange (32.1.0)** — new "Title line as wide as the text" option on the Titles
  tab. Sets each title's extension line to match the title text length, with a configurable offset
  in mm. Mutually exclusive with "Title line as wide as the view".

## [8.20.0] — 2026-12-14

### Added
- **Reference Section Head Placer (16.0.0)** — Roof Opening Detection feature: detects all roof
  openings (Opening elements on roofs and ShaftOpening elements intersecting roof bounding boxes),
  lists each with size info (diameter, radius, bounding box dimensions). Per-opening drafting view
  picker sourced from user-selected sheets. Places reference sections sized to opening bounding box
  plus a configurable margin. Lazy-loaded at Background dispatcher priority so the window opens
  instantly.

## [8.19.0] — 2026-12-12

### Added
- **Roof SSL Note V001 (1.0.0)** — places text notes on selected roofs in plan view showing
  their SSL (Structural Slab Level — bottom elevation from survey point). Optionally includes
  TOS (Top of Slab) and FFL (Finished Floor Level) as user-typed values. Finds the floor
  geometrically directly underneath each roof, shows a comparison table (Roof SSL vs Floor Top
  Elevation), and supports 4 placement positions with an inside/outside area threshold rule.

## [8.18.0] — 2026-12-11

### Added
- **Callout To Section View Placement (22.0.0)** — callout orientation toggle (Horizontal /
  Vertical) controls whether the placed callout rectangle is landscape or portrait. Reset UI
  button clears all selections, filters, bulk-fill combos, callout size and orientation back
  to defaults.
- **Section Roof Detail Lines V004 (4.0.0)** — individual control for 3 text notes and 3 filled
  regions. Each text note has its own enable tick box and a position dropdown (Top-Left, Top-Centre,
  Top-Right, Centre-Left, Centre, Centre-Right, Bottom-Left, Bottom-Centre, Bottom-Right) relative
  to the section crop box. Each filled region has its own enable tick box and hatch-type dropdown.
  When the source is "This sheet", every section on the sheet is now ticked by default (removed the
  per-run cap). Settings migrate automatically from V003.

### Changed
- **Ribbon:** Section Lines dropdown now shows V004 on top (highest version first), with V003
  labelled "Section Lines (V003)".
- **Roof Edge Around Sections V007 (7.4.0)**
  - **Intersection detection:** before creating sections, the tool now detects when planned
    sections' 2D (plan-view) bounding boxes overlap. When overlaps are found, a confirmation
    popup lists each intersection group with checkboxes so the user can pick which section(s)
    to keep. Only the kept sections are created.
  - **Arc/curve edge chord:** when a roof boundary edge is an arc or curve (not a straight
    line), the section is now placed along the chord (straight line between the arc's
    endpoints) instead of skipping the edge. The log notes when a chord is used.

## [8.17.0] — 2026-12-11

### Added
- **Roof Isolated 3D Views V001 (1.0.0)** — select multiple roofs, create a separate 3D view
  with a tight section box for each one. Options: align section box to the longest roof edge,
  configurable margin, token-based naming pattern with live preview ({RoofType}, {RoofFamily},
  {Level}, {Id}, {Index}, {Date}), 3D view type and template selection, detail level and
  visual style. Advanced DataGrid with per-row include/exclude, edge length, preview name and
  status. Batch progress, metric summary tiles, real-time log with Copy/Clear. Settings
  persisted to `%AppData%\Revit26_Plugin_Revised\RoofIsolated3DViews\settings.json`.

## [8.16.0] — 2026-12-10

### Added
- **Section Roof Detail Lines V003 (3.0.0)** — structural column and structural framing cut profile
  tracing with per-side control (top, left, right), Independent or Adjacent-to-roof mode toggle,
  3 free-form text note annotations placed near the top-left of each section, 2 filled region hatches
  (100 x 100 mm, user-selected type saved for reuse) placed side by side at the centre, and annotation
  collision avoidance that nudges new items away from existing ones. Reads from both the host model and
  linked files. Settings migrate from V002 automatically.

## [8.15.1] — 2026-12-10

### Fixed
- **Creaser Adv 12.1.1 (V012/V011/V010)** — detail items were not placed when the plan view's
  cut plane is offset from its associated level. The projection used the level elevation
  (`GenLevel.Elevation`) instead of the view's actual plane (`Origin.Z`), so every line was
  off-plane and Revit rejected all placements with "The line is not in the plane of view."

**User notes**
- Views whose cut plane sits at the level elevation were unaffected; the bug only appeared when the
  view range places the cut plane above or below the level.

## [8.15.0] — 2026-12-09

### Added
- **Sheet Auto Rearrange 32.0.0 (V032)** — new **Rearrange V032** button, at the top of the *Rearrange* dropdown
  (Sheet Create panel, slide-out). Same as V031 (Order tab included), plus a **Titles** tab for the view titles:
  - **Pack each view with its title**: a view takes up its box plus its title, so a title never overlaps the
    view below it or runs out of the usable area.
  - **Same title position for every view**: each title's left edge goes on its view's left edge, its top a set
    gap below the view (default 3 mm).
  - **Title line as wide as the view**: sets each title's extension line to its view's width.
  - **Line up titles in each row**: views in a row are bottom-aligned and get the same title band, so their
    titles share one line. Needs the same title position; it sets *Align rows* to Bottom.
  - The live preview draws each view's title under its box.

**User notes**
- All title options are off by default, so V032 lays out a sheet like V031 until you tick one.
- Only a title's position and line length change. Its text (Title on Sheet, viewport type) is never edited.
  A title that cannot be changed (for example an element owned by another user) is left as it is and reported
  in the log.
- V032 saves its settings to its own file, `settings_v032.json` (format 4). On first open it carries every value
  over from V031's `settings_v031.json`, or else from `settings.json`. V031, V030, V029 and V028 stay in the
  dropdown unchanged and keep their own settings files.

## [8.14.0] — 2026-12-09

### Added
- **Sections To Sheet 1.3.0** — the sections can now go on an **existing sheet**, not only on a new one.
  The *New Sheet* card is now **Target Sheet**: pick **New sheet** (as before) or **Existing sheet** and choose the
  sheet. For an existing sheet, choose what happens to what is already on it:
  - **Use free space**: nothing on the sheet moves. The sections go in the largest empty area inside the
    margins (kept clear of every view, schedule and other item by the smallest gap), laid out as before.
  - **Re-arrange, existing first**: every view on the sheet, pinned ones too, is laid out again together with
    the sections, the sheet's own views first in their current order and the new sections after them.
  - **Re-arrange all, mixed**: every view on the sheet, pinned ones too, and the sections are sorted together
    by the *Order* setting (Plan / Number / Scale / Size) and laid out again. Sheet views with no marker in the
    source view come after the marked ones in Plan order.
  - In both re-arrange modes pinned views are unpinned and left unpinned. Schedules, text and other items stay
    where they are and are kept clear of. A view owned by another user stays where it is (with a warning).
  - Views already on the sheet keep their detail numbers; new sections continue from the highest number on it.
  - Sections that don't fit go on extra new sheets (title block, number and name from the card), or are
    skipped when *If it doesn't fit* is set to skip.
  - The preview shows the existing sheet with its own title block: items that stay in grey, its views that move
    in navy, and the empty area used in green. The button reads **Place on &lt;sheet&gt;**, and the confirm card
    also opens before views already on the sheet move. Still one Undo step.

**User notes**
- New sheet stays the default, so the tool works as before until you pick Existing sheet. The settings file
  moves to version 2 and remembers the target and the last sheet chosen; older settings files load as before.
- A ticked section that is already on the target sheet is not moved again.

## [8.13.0] — 2026-12-09

### Changed
- **Wet Area Waterproofing 2.3.0 (V002)** — step 4 **Plans and sections** has a new layout:
  - **Left:** a settings column with **Plans**, then **Sections** (Section settings open; Callout settings, Search
    targets in and Fixture keywords folded).
  - **Right:** the **section targets grid**, one line per target: tick · drag handle · **#** (priority) · **On** ·
    **Target** · **Mode** · **Per item** · **Length mm** · **Points to** (drafting view with its sheet / bubble) ·
    **Rooms found** · **Will make** · **Status**. Click a header to sort; **All / On / Problems** chips and a search
    box filter the rows; **Columns ▾** hides columns (remembered next time); **Reset to defaults** puts the targets back.
  - Drag a row by its handle (or use ▲ ▼ in the details) to change the priority. Higher rows still win when a room
    would get more than six sections.
  - Tick rows to **Set for ticked**: mode, per item, length, turn on / off, or open Assign drafting views.
  - **Details pane** under the grid for the selected target: on, mode, per item, length, its drafting view search
    (with sheet and bubble), **Assign drafting views…**, and **Found in rooms**: how many ticked rooms have a match,
    which rooms have none, and where the six-section limit drops a section.

### Added
- Section target counts before the run (Rooms found, Will make, Status, footer totals), worked out from the rooms
  ticked in step 1 with the same planning as the run.

**User note:** what the run makes is unchanged, and settings files still load as before (the target order, on/off,
mode, length and drafting views are saved as before). The counts use the rooms as last read from the model: press Refresh
after changing the model. The Review (step 5) still lists every section exactly. Columns hidden with Columns ▾ are
remembered in the settings file (new optional field `Grid.TargetHiddenColumns`; older files show every column).
V001 shares the settings file: saving from V001 forgets that list, so the columns show again.

## [8.12.0] — 2026-12-09

### Added
- **Section Roof Detail Lines 2.0.0 (V002)** — a second version of **Section Lines**, alongside V001, that no
  longer needs the sections to be on a sheet and drives them from an advanced grid. V001 is untouched and still on
  the ribbon.
  - **Three sources.** *This sheet* is V001's behaviour, the Section and Detail viewports on the active sheet.
    *All sections in model* lists every section and detail view in the document, placed or not. *Current selection*
    takes what is selected in the project browser — sections, or whole sheets, which expand to their sections. The
    window now opens from any project view: with no sheet in play it starts on *All sections in model* instead of
    refusing.
  - **Include sections already placed on a sheet.** A tick box above the grid. A section that is on a sheet is
    listed **if and only if** it is ticked; unticked, the grid lists only sections on no sheet — the quick way to
    find exactly the ones V001 could never batch. The count line under the grid always says how many are listed and
    how many are hidden, so nothing disappears silently. The box is disabled in *This sheet* mode, where every
    section is on the sheet by definition. Default ticked, and the choice is remembered.
  - **An advanced sections grid** in place of V001's list: sort by any column (Shift+click stacks a second), a
    per-column filter pop-up (contains, a tick list, or a scale range), a search across every column, group by
    sheet, status or on-sheet, a column chooser, and a tri-state header tick box that acts on the rows the grid is
    showing. Columns: sheet, detail number, section, type, scale, crop, on sheet, elements, status and result. The
    sort, filters, grouping and column layout are remembered.
  - **A result per section.** After a run each row says what happened to it — lines created, roofs and walls cut,
    lines already there, elements skipped — instead of one count for the whole run.
  - **A two-phase read.** Listing the sections no longer reads what each one shows, so the window opens quickly on
    a large model; the elements are read for the **ticked** sections only, a moment after a tick changes or at once
    from **Read elements**. *This sheet* keeps V001's eager read, since a sheet has few sections. Cancel stops a
    long read.
  - **Its own settings file**, `settings_v002.json` in the same folder, seeded once from V001's `settings.json`, so
    the two versions can be run side by side without overwriting each other's choices.
  - 74 unit tests in `Tests/SectionRoofDetailLinesV002.Tests` cover the grid engine and the settings migration.

### Changed
- **Section Lines** on the **Detail Lines** panel is now a pulldown (`Pulldown_SectionRoofDetailLines`) holding
  **Section Lines** (V002, first, its icon on the button) and **Section Lines (classic)** (V001). The V001 button
  keeps its internal name, `Btn_SectionRoofDetailLines_V001`.

### User notes
- **V001 is unchanged and still there.** Nothing about the classic tool moves, and its settings file is only read,
  never written, by V002.
- **A section on no sheet has no sheet or detail number.** Those two columns read as empty and an em dash, and the
  row sits in the grid's "Not on a sheet" group.
- **Elements fill in for ticked sections only.** An unticked row's Elements column reads as an em dash — that is
  "not read yet", not "nothing there". Tick it, or press Read elements.
- **Link visibility is still the deliberately generous bounding-box test** V001 uses: an element of a loaded link
  whose bounding box meets the section's extent is listed, whether or not Revit would draw it.
- **The 10-sections-per-run cap is still only a warning**, not a block — ticking more says so and runs anyway, in
  one Undo step.
- Unverified on a live model: this container has no Revit, so the new collectors, the two-phase read and the
  per-section results are written to the documented API and tested only in the Revit-free Core (74 unit tests).

## [8.11.0] — 2026-12-09

### Added
- **Model Change Tracker 1.3.0 (V001)** — snapshot A vs snapshot B comparison completed:
  - **Swap A/B:** a swap button (⇄) next to the A and B pickers reverses the two sides.
  - **Pre-flight validation:** the compare no longer starts until the selection is usable — both A
    and B must be chosen, and the same snapshot on both sides is rejected with a clear message.
  - **Ordering warning:** when snapshot A is newer than snapshot B the log warns that added and
    deleted are reported relative to A, so the result reads backwards, and points at Swap A/B.
  - **Scope-mismatch warning:** comparing snapshots taken with different scope modes or scope
    details warns that elements outside both scopes are reported as added or deleted.
  - **Compared-sides line:** the results grid now shows which two snapshots (with their dates), or
    which baseline and the current model, produced the results; the Excel report header carries the
    same line ("Compared: …").
  - **Changed By for snapshot-to-snapshot compares:** snapshots do not store the last-changed-by
    user, so it is read from the live model for elements that still exist there (the current owner
    of the last change), with a log note saying where the values came from and how many elements
    were not found.
  - Switching to *Compare Two Snapshots* preselects the newest snapshot as B and the one before it
    as A.

### Fixed
- **Model Change Tracker 1.3.0 (V001)**:
  - **Accept wrote to the wrong snapshot:** in A/B mode, Accept recorded acceptances against the
    snapshot flagged as baseline instead of snapshot A — they landed in the wrong file, or failed
    with "No baseline set" when no snapshot carried the flag. Accept and the Excel export now both
    use the left side of the comparison that produced the results.
  - **Sync-staleness dialog in A/B mode:** the "last sync was …" warning was shown before a
    snapshot-to-snapshot compare, which never reads the live model. It is now limited to compares
    against the current model.
  - **Color View on snapshot pairs:** elements were resolved by the ElementId stored in the
    snapshot, which may belong to a different element in the current model (or to none). Elements
    are now resolved by UniqueId first, and the log reports how many of the changed elements were
    found in the current model.
  - **A/B selection lost on refresh:** taking or deleting a snapshot rebuilt the snapshot list and
    cleared snapshot A, snapshot B, the baseline flag and the selected snapshot. All four are now
    restored by file path.
  - **Compare-mode flags could both be set** when changed from code (the radio buttons kept the UI
    consistent but the view model did not). The two flags are now mutually exclusive.

### Changed
- **Preview page** `Claude/Previews/ModelChangeTracker_V001_Window.html` no longer overflows at
  phone width: the fixed-width window mock-ups stay inside their own scroll boxes.

## [8.10.1] — 2026-12-08

### Fixed
- **Scope Box From Detail Lines 1.0.1 (V001)** — the tool window would not open. Pressing the ribbon
  button failed with *Set property 'System.Windows.FrameworkElement.Style' threw an exception*, because
  the view name in the *Picked In* header card asked for `DetailValueText` as its style, and
  `DetailValueText` is a colour in `Shared/SharedStyles.xaml`, not a style. The card now uses the
  `FieldValue` text style.
  - **User note:** the window opens again. Nothing about picking lines, planning or creating boxes
    changed; the only visible difference is the view name in the *Picked In* card, which now reads in the
    standard field-value size and colour instead of not rendering at all.
## [8.10.0] — 2026-12-07

### Changed
- **Sections To Sheet 1.2.0 (V001)** — the status bar at the bottom of the window now shows how far a run
  has got. While the views are measured and placed, the bar fills and the text names the step and the
  view, for example *Step 1 of 2 · Measuring view 6 of 8…* and *Step 2 of 2 · Placing view 5 of 8 on
  sheet A-302…*. Before, the bar only moved back and forth. Cancel (or Esc) can now also stop the run
  while views are being taken off their old sheets, while empty sheets are checked and just before the
  change is saved. It still asks *Cancel the process?* first and undoes everything the run did.
  Refresh and Pick keep the moving bar.
  - *User note:* nothing else changed: same layout, same sheets, one Undo step.

## [8.9.0] — 2026-12-07

### Added
- **Sheet Text Replace 1.5.0 (V001)** — the preview grid is an advanced grid. Nothing about finding and
  replacing changed: same matching, same prefix / suffix / trim, same formatting kept, same skip reasons,
  one undoable transaction. Everything below only changes what the grid shows.
  - **A row filter box and status chips** above the grid. The box keeps the rows whose view name, current
    text, new text or status badge contains what you type. One chip at a time, each with its count: before
    Apply *All*, *Will change*, *Excluded*, *Cannot change*; after Apply *All*, *Changed*, *Skipped*,
    *Failed*. The ✕ beside the box clears both.
  - **Group by view** — a collapsible header per view with its match count and a *Tick / untick all* button
    for that view's rows alone.
  - **Sortable headings.** *View*, *Matches*, *Current text*, *New text*, *Size*, *Status* and *Note id*
    sort A→Z, then Z→A, then back to the order the notes were read. The line above the grid says what it is
    sorted by, how many rows are shown and how many rows are picked.
  - **Three extra columns**, off by default, from a **Columns ▾** chooser: *Matches* (how many times the
    found text occurs in the note), *Size* (lines · characters) and *Note id* (for Revit's Select by ID).
    The chooser also holds *Reset the grid*.
  - **Several rows at once.** Ctrl-click and Shift-click pick rows; **Space** ticks or unticks them,
    **Enter** shows one in Revit, **Ctrl+C** copies them as a table. The right-click menu adds *Tick /
    Untick picked rows*, *Tick these rows only*, *Swap ticks on the shown rows*, *Show this note in Revit*,
    *Copy picked rows as a table* and *Copy the whole table*; *Copy full text* is unchanged.
  - **Copy table** and **Export CSV…** write the shown rows with ten columns: ticked, view, view type,
    matches, lines, characters, current text, new text, status, note id. The CSV is UTF-8 with a BOM.
  - **Compact** puts every row on one line, for scanning many matches.
  - The grid set-up — grouping, compact, the extra columns, the chip and the sorted column — is saved in the
    tool's existing `settings.json` (format version 2) beside the search.

### Fixed
- **Sheet Text Replace** — a note of several lines was cut off after the first line in the preview grid,
  because the shared DataGrid style fixes the row height at 30px. A row now grows to fit the note (use the
  new **Compact** tick box for the old one-line rows). The row tooltip also shows the note's whole text.

### Changed
- **Sheet Text Replace** — the header tick box and **Copy all found** work on the rows the grid *shows*.
  Rows a filter hides keep their ticks, so filtering never changes what Apply will do; with no filter on,
  both behave exactly as before.

### User notes
- **Your searches and your settings carry over.** A `settings.json` written by 1.3.0 or 1.4.0 loads as it
  always did and the grid opens at its old plain look — no filter, no grouping, no extra columns, rows in
  the order they were read. The first time you change the grid, the new section is written.
- **The grid starts as it always did**, so if you change nothing you will not notice a difference except
  that multi-line notes are no longer cut off.
- **Not tried on a live model** — this container has no Revit, so the grid was checked by building the
  plugin (0 errors), by the tool's unit tests (15 passed) and by the HTML preview, not by opening the
  window in Revit.
- UI preview: `Claude/Previews/SheetTextReplace_V001_Window.html` —
  https://claude.ai/artifact/LxxGnNzqsiadFD8vc2Htrc

## [8.8.0] — 2026-12-05

### Added
- **Divide Inner Loops 13.0.0 (V013)**, **Inner Loops And Perpendicular 8.0.0 (V008)**, **Floor Divide
  Inner Loops 2.0.0 (V002)** and **Floor Inner Loops And Perpendicular 2.0.0 (V002)** — the four inner-loop
  shape-point tools, each as a new build beside the one it replaces, with a redesigned window. How the
  openings are found, how the points are planned and how they are written to the slab shape editor are the
  V012 / V007 / V001 code, carried over unchanged.
  - **Two columns instead of one tall stack.** The grid (both grids, in Loops + Perpendicular) takes the
    left side at full height; the metric tiles, the division or perpendicular settings and the Select All /
    Clear / Re-analyze buttons move into a panel on the right. They used to sit above and between the grids,
    so on a full roof the grid was the part that got squeezed.
  - **Every grid column has a fixed width.** No column is left to stretch, in any of the four windows. The
    openings grid is 44 / 56 / 84 / 96 / 84 / 96 / 72 / 56 / 52 / 58 / 68 px, which all fit side by side at
    the new window width; narrow the window and the grid scrolls sideways instead of squashing the columns.
    Three headers were shortened to fit and carry the full name on a tooltip: *Selected* → *Sel.*,
    *Perimeter (mm)* → *Perim. (mm)*, *Existing* → *Exist.*
  - **The activity log starts closed**, with its line count in the header; Copy All, Copy Selected and Clear
    are unchanged.
  - **Bigger window:** 1180 × 820, minimum 1000 × 640 (Inner Loops was 1000 × 760, Loops + Perpendicular
    1000 × 820).
  - **Group proximity (mm)** is editable in the two Loops + Perpendicular windows. The setting was always
    there at 500mm; the old window never showed it.
- **Ribbon** — the Floor Points panel's **Inner Loops** and **Loops + Perp.** are pulldowns now, like the
  roof panel's: V002 on top, V001 under it. The roof panel's two pulldowns gain V013 and V008 at the top of
  their lists. No button name, label or panel changed.

### User notes
- **Nothing you do with these tools changes.** Same openings found, same points planned, same points added,
  same single Undo. If a run gave you 18 points before, it gives you 18 now.
- **The older builds are still there.** V012, V007 and the floor V001s stay on the ribbon, one step down
  their pulldowns, so you can go back to the old window at any time. Combined Roof Tools is untouched — it
  runs its own older versions (Inner Loop Divider V009, Loops + Perpendicular V005).
- **The old windows will show the new version number** in their title bars, because each tool has one entry
  in the catalogue. That is how V010 and V011 already behave; it does not change what they do.
- **Not tried on a live model** — this container has no Revit, so the redesign was checked by building the
  plugin (0 errors) and by the HTML preview, not by opening the windows in Revit. The code behind them is
  byte-for-byte the code that was already in use.
- UI preview: `Claude/Previews/InnerLoopTools_Windows.html` —
  https://claude.ai/artifact/Hxd6LqpeAjQAAZgvQtv7Ms

## [8.7.0] — 2026-12-04

### Added
- **Base and Nearest Level 1.2.0 (V001)** — a **Write to Selection** button in the footer, beside Write
  Parameters. It writes the four parameters on whatever is selected in Revit at that moment, and on
  nothing else, whatever the grid holds.
  - One press does the work of Load Selection, Read Levels and Write Parameters, scoped to the selection:
    the grid is replaced by the selected elements, every one of them is ticked, their categories are
    ticked, and the write covers exactly that set — so what the window shows afterwards is what was
    written. Selected elements with no level are left out and reported, as Load Selection reports them.
  - The pre-checks still run and still block, the Overwrite tick and the "replace existing values?"
    confirmation still apply, and the four parameters are still bound only to the categories in play —
    here, the categories of the selection.
  - The button needs the four target parameters chosen and nothing else; it brings its own elements, so
    no list and no earlier Read Levels. An empty Revit selection is reported in the log when the button
    is pressed, rather than greying the button out for no visible reason.
  - *User note:* Write Parameters is unchanged and still writes to every ticked row of the grid. Use
    Write to Selection when you want a handful of elements done without touching the rest of the list.

## [8.6.0] — 2026-12-04

### Added
- **Scope Box From Detail Lines 1.0.0 (V001)** — a new tool on the **Sheet Create** panel's slide-out
  (*Scope Box From Lines*), after Rearrange and Arrange Views. Pick the detail line that sets out a plan area and
  get a scope box on it.
  - **One line, one box.** The box is centred on the line's midpoint and turned to the line's angle, so a rotated
    setting-out gives a rotated box. Angles are folded into (−90°, 90°], since a scope box is symmetric.
  - **A closed loop, one box.** Pick a loop of lines and the box covers the loop, aligned to its longest edge.
    Loops do not have to be rectangular. Endpoints within the tolerance (5 mm by default) count as joined; a wider
    gap is reported and the pick falls back to one box per line, never silently bridged.
  - **Fit, stated per row.** The Revit API cannot create a scope box or set its width and height, so the new box is
    a **copy of a template scope box already in the model** and carries that box's size. Each row says whether the
    template covers what you picked — *fits · 1200 / 800 mm spare*, or *short by 300 mm*. A row the template does
    not cover is blocked until you tick **Place anyway**.
  - **Names.** A pattern with `{n}`, `{level}` and `{view}`; a name already used gets a `-2`, `-3` suffix, since
    Revit needs scope box names to be unique.
  - **Crop mode.** Instead of a box, crop the active view to the picked loop exactly, at any size or shape
    (`ViewCropRegionShapeManager.SetCropShape`). No scope box, so nothing is shared with other views.
  - **Nothing happens until Create.** The grid is a plan; the model is untouched while you look at it. Each box is
    its own transaction inside one transaction group, so a row that fails rolls back alone and the rest still go in.
  - The new boxes are ordinary scope boxes: they take a name, can be assigned to views and to grids and levels, and
    **Plan From Scope Box** collects them like any box drawn by hand.

### Changed
- **Ribbon** — the Sheet Create slide-out now holds three items (Rearrange, Arrange Views, Scope Box From Lines).
  No new slide-out; the five visible items are unchanged.

### User notes
- **The tool needs one scope box in the model to copy.** With none, it says so and offers to hand over to Revit's
  own Scope Box command so you can draw one at the size you want. Keeping a few template boxes at your standard
  plan sizes is what makes the tool quick.
- **Box size is never set by the tool** — only its position, rotation and name. If no template covers an area, draw
  a bigger one once and it is there for every later run.
- **Pick in a plan view.** Detail lines are view-specific, and only in a plan do their X and Y match the model's, so
  the tool refuses to pick anywhere else.
- Straight detail lines only: an arc sets out no single direction, so arcs are listed as skipped.
- Unverified on a live model: this container has no Revit, so the copy/move/rotate of a scope box is written to the
  documented API and tested only in the Revit-free Core (55 unit tests). The first run logs whether the scope box
  "Height" parameter is writable, which decides whether a later version can set the vertical extent too.

## [8.5.0] — 2026-12-02

### Fixed
- **Model Change Tracker 1.2.0 (V001)** — critical bug fixes and edge-case hardening:
  - **Dispose race condition:** Dispose now ensures the color-view removal action completes on
    the Revit thread before the ExternalEvent is disposed, preventing a silently skipped cleanup.
  - **Action queue lost actions:** `RevitActionHandler` now uses a `ConcurrentQueue` instead of
    a single pending field — back-to-back `Enqueue` calls no longer silently drop the first action.
  - **ScopeCollector Classify(null):** `GetModelCategories` was calling `Classify(null)` which
    always returns `Excluded`, making the filter a no-op. Now checks `BuiltInCategory` directly
    against the excluded set.
  - **Datum category name:** reference planes were listed as `OST_ReferencePlanes` (non-existent);
    corrected to `OST_CLines`.
  - **ViewNavigator redundant UIDocument:** `FindBestView` was creating `new UIDocument(doc)`
    instead of using the `uiDoc` already passed from the caller.
  - **ViewNavigator O(n) visibility:** `IsElementVisibleInView` iterated every element in a view
    to check visibility; replaced with `ElementIdSetFilter` for O(1) lookup.
  - **DiffViewer ignores SnapshotA:** `ViewDiff` always used the baseline snapshot, ignoring
    `SnapshotA` in snapshot-vs-snapshot mode. Now consistent with Compare.cs.
  - **Constructor double GetCloudModelPath:** called twice without try/catch, could throw on
    non-cloud models. Now uses the existing `GetModelGuid()` helper which handles exceptions.
  - **Sync staleness cross-document leak:** static `LastSyncOverride` persisted across different
    documents. Added per-document scoping so opening a new project doesn't use stale timestamps.
  - **Excel export file lock:** when the previous export is open in Excel, `SaveAs` now catches
    `IOException` and writes to an alternate timestamped file instead of failing.
  - **Snapshot name MAX_PATH:** long snapshot names could exceed Windows path limits. Names are
    now capped at 100 characters.
  - **ColorViewOverlay doc comments:** corrected misleading "Must be called inside a Transaction"
    to "Must be called inside an API context" (methods create their own transaction).
  - **ElementId overflow (int→long):** `SnapshotRecord`, `ChangeRow`, `ElementSnapper`,
    `SnapshotStore`, `ColorViewOverlay` and `Compare.cs` now use `long` for Revit 2026's 64-bit
    `ElementId.Value`, preventing silent truncation on models with large element IDs.
  - **Connection string injection:** `SnapshotStore` now uses `SqliteConnectionStringBuilder`
    instead of string interpolation, preventing file paths containing `;` from being parsed
    as extra connection-string parameters.
  - **Acceptance check O(n*m):** `CheckAcceptance` replaced `acceptanceSet.Any(StartsWith)`
    with a proper `HashSet.Contains` lookup — O(1) per row instead of O(n).
  - **Geometry detail level:** hash computation now uses `ViewDetailLevel.Fine` instead of
    `Coarse`, preventing phantom diffs between snapshots taken in different detail levels.
  - **Geometry-only change label:** when hash differs but no parameter diff is found, the row
    now shows "(geometry changed)" with an explanatory note instead of generic "(hash changed)".
  - **WorksharingReader batch caching:** `GetLastChangedByBatch` caches results per ElementId,
    avoiding redundant `GetWorksharingTooltipInfo` API calls on duplicate IDs.
  - **ScopeCollector int cast:** `GetModelCategories` now uses `long` for category ID to match
    the Revit 2026 API.
  - **Duplicate parameter handling:** `ElementSnapper` now uses `TryAdd` (first-wins) for
    parameters with the same name from different groups, ensuring consistent diffs.

## [8.3.0] — 2026-12-02

### Added
- **Model Change Tracker 1.0.0 (V001)** — new QA tool that snapshots a workshared Revit model and
  compares it against a later state to detect unintended changes. Designed for post-shop-drawing
  submission tracking on ACC projects with up to 50 modellers.
  - **3 scope modes:** Sheets (via viewports), 3D View (visible elements), Categories (model-wide).
  - **4 element classes:** Model, Annotation, Datum, Sheet & Revisions — captured in every snapshot,
    filtered at compare time.
  - **SQLite snapshot storage** with auto-named files, editable names, notes, pin/baseline support
    and model GUID filtering. Uses `e_sqlite3` to avoid Revit's built-in `sqlite3.dll`.
  - **Two-pass change detection:** SHA-256 hash for fast mismatch, then param-by-param JSON diff
    only on mismatches.
  - **"Changed By"** via `WorksharingUtils.GetWorksharingTooltipInfo` — shows who last touched
    each changed element.
  - **Sync staleness warning** before compare (file-based worksharing; skipped for ACC cloud models).
  - **Compare baseline vs current model** or any two snapshots.
  - **Ignore list** for auto-changing parameters (persisted in settings.json).
  - **Results DataGrid** with text filter, select all/clear, sort by any column.
  - **Accept changes** with note and audit trail (stored in the baseline's SQLite file).
  - **Excel export** via ClosedXML with styled headers, colour-coded rows and summary sheet.
  - **Color View overlay** that highlights changed elements (red = modified/deleted, green = added).
  - **Click row → select & zoom** via `ViewNavigator.SelectAndZoom`.
  - *User note:* workshared models only. Snapshots are stored per model under
    `%AppData%\Revit26_Plugin_Revised\ModelChangeTracker\Snapshots\<ModelGUID>\`.

## [8.4.0] — 2026-12-02

### Added
- **Model Change Tracker 1.1.0 (V001)** — five new features:
  - **Category breakdown chart:** after compare, an expandable table shows changes grouped by
    category with Modified / Added / Deleted / Total counts, sorted by total descending.
  - **Parameter-level diff viewer:** select a result row and click "View Diff" to see a
    side-by-side comparison of every parameter's baseline vs current value, with status
    (Changed / Added / Removed / Unchanged).
  - **Snapshot-vs-snapshot UI:** "Compare Two Snapshots" mode now shows explicit A: and B:
    dropdown selectors instead of always using the baseline as the left side.
  - **Family instance geometry diff:** element hashing now includes solid volume, face count
    and solid count from the element's geometry (including GeometryInstance recursion). Detects
    geometry changes even when parameters are unchanged. Geometry summary (volume, face count,
    solid count) is also written to the snapshot DataJson.
  - **Report templates:** Excel export now includes a professional header block (project name,
    date, baseline, scope), a "Changes by User" breakdown table, and a sign-off section
    (Reviewed By / Approved By / Notes area) on the Summary sheet.

## [8.2.1] — 2026-12-01

### Fixed
- **Roof Detail Line Intersect 14.2.1 (V014)** — running the tool on a roof that already had a slope (for
  example from Auto Slope or drains), or on a new roof with a Base Offset From Level, no longer stops with
  *"Slab Shape Edit failed. The Floor or Roof or Toposolid is too thin for its given type."* Every point used
  to be placed at one shared height: the roof's lowest shape point, or the level elevation when the roof had
  none. That pulled the roof down at each point, further than its variable layer allows. Each point is now
  placed on the roof's current top surface at that spot, so adding points no longer changes the roof shape.
  A point that is not over the roof's top surface is skipped and logged.
  - *User note:* new points now keep the roof's current height. Set their elevations afterwards (Modify Sub
    Elements or a slope tool) instead of expecting them at the lowest point.

## [8.2.0] — 2026-12-01

### Changed
- **Base and Nearest Level 1.1.3 (V001)** — the Categories grid now opens with **every level-based category
  the load found ticked**, instead of only Roofs, Floors and Walls. The four parameters and the re-host
  therefore cover everything that was loaded unless you narrow it yourself.
  - *User note:* this changes what a first run touches. Writing is still limited to ticked categories and
    ticked rows, so untick what you do not want before pressing Write Parameters. If you already use the
    tool, the categories you last had ticked are still remembered and restored — you only see the new
    default on a machine that has no saved settings for the tool, or after the settings file is cleared.
  - The "Roofs, Floors, Walls" preset button is unchanged and still ticks exactly those three; the
    "All level-based" button now matches what the window opens on.

## [8.1.0] — 2026-12-01

### Added
- **Sheet Auto Rearrange 31.0.0 (V031)** — a new version next to V030 with an **Order** tab (Layout · Order ·
  Spacing · Advanced):
  - **View order.** *Best fit* packs by size as before; your order now decides between views of the same size.
    *Keep my order* places the views exactly in your order, left to right, wrapping to the next row (the fill
    strategy is not used).
  - **Drag and drop.** Drag a group or a view by its ⠿ handle onto another to move it there, or use ▲ ▼. The
    first order is the sheet's reading order (top row first, left to right); **Reset to sheet order** returns to it.
    With grouping on, a view stays in its own view-type group.
  - **Group by view type** (V030's *Priority groups*, moved here from Advanced) with a **placement rule** per
    group: *New row* (default, the V030 behaviour), *Continue* (beside the group before it when there is room),
    *Left strip* / *Right strip* (a full-height column as wide as the group's widest view), and *Top left*,
    *Top right*, *Bottom left*, *Bottom right* (pinned to a corner). Strips and corners are placed first; the
    other groups fill the larger rectangle that is left, and Sheet position and Align & Distribute act inside it.
  - **Presets.** Save the grouping, order mode, group order, rules and view order under a name; apply it on any
    sheet (views are matched by name) or delete it.
  - The live preview follows every move and rule.

### Changed
- **Ribbon:** the **Rearrange** pulldown holds **V031** (first, its icon on the button), V030, V029, V028.

*User note:* V031 keeps its settings in `%AppData%\Revit26_Plugin_Revised\SheetAutoRearrange\settings_v031.json`
(format 3). The first time it opens it copies every option from the `settings.json` that V028–V030 use, so nothing
has to be set again; V028–V030 keep using `settings.json` and are unchanged. With grouping off and *Best fit*,
V031 packs like V030, except that views of exactly the same size may swap places, because the order between them
now follows the sheet's reading order (or yours) instead of Revit's internal order.

## [8.0.1] — 2026-12-01

### Fixed
- **Base and Nearest Level 1.1.2 (V001)** — the tool no longer fails to open. The Activity Log header
  applied the `LogHeaderToggle` style (a `ToggleButton` style) to an `Expander`, so loading the window
  threw `'ToggleButton' TargetType does not match type of element 'Expander'` and the command stopped
  with the rollback dialog. The log header is now a `ToggleButton` with that style and the log body is
  shown or hidden by its state, matching every other tool.
  - *User note:* the Activity Log still opens and closes the same way, remembers its state between runs,
    and still opens by itself when an error is logged.
- Plugin `<Version>` in `Revit26_Plugin_Revised.csproj` was still 7.41.0 after the 8.0.0 release; it now
  matches this changelog.

## [8.0.0] — 2026-11-28

### Added
- **Wet Area Waterproofing 3.0.0 (V003)** — a new version next to V002, redesigned around four steps shown one at a
  time under a step bar: **Find rooms · Roof · Mapping · Review & run**. A passed step is clicked to change it.
  - **Mapping step.** Choose which elements get a cut, where the cut goes and what is placed:
    *Category → Type → Cut at → Place as → Points to.* Place as is set per row: **Section**, **Callout**,
    **Ref. section** or **Ref. callout**. Type is *Any type*, *Keywords* or *Picked types* (a tick list of the
    loaded "Family : Type" names). Rows can be added, removed, renamed and reordered; rows higher up win when a
    room would get more than six cuts.
  - **Categories to load.** Tick the host and the links to look in, and pick the categories to read. Defaults:
    Doors, Walls, Plumbing Fixtures, Pipe Accessories. **+ Add category** searches as you type and offers only
    categories that have elements in the ticked models; the full category list is never shown. **Load types**
    reads only those categories and fills each row's type list and *Found* count.
  - **Default mapping:** Door threshold (Ref. section), Wall upturn at the longest wall (Ref. section), Wall corner
    (Ref. callout, off), WC (Ref. section), Shower / bath (Ref. section), Basin (Callout, off), Floor drain in Pipe
    Accessories and Plumbing Fixtures (Ref. callout), Full room H + V (Section).
  - **Also in…:** a row can read more than one category (under its category box), as the drain row does.
  - **Walls:** a wall row with picked wall types cuts only the room edges that run along a wall of those types.
  - **Memory:** models, categories and mapping rows are saved in
    `%AppData%\Revit26_Plugin_Revised\WetAreaWaterproofing\settings_v003.json` (format version 2).
  - Outline problems and the boundary-repair settings now sit beside the room list in step 1 (V002's separate
    "Check outlines" step is gone). Plan, section-view and callout settings are in the Mapping step's **Views** card.
  - Excel report: the Sections sheet's *Target* column shows the mapping row's name; the Settings list gets two
    rows at the end, *Mapping categories* and *Mapping models*. No column was renamed or moved.

### Changed
- **Ribbon:** the **Wet Area Waterproofing** pulldown holds **V003** (first, its icon on the button) and **V002**.

### Removed
- **Wet Area Waterproofing V001** is off the ribbon (button `Btn_WetAreaWaterproofing_V001`). Its code stays in
  `Menu/Sheet/WetAreaWaterproofing_V001`. This is why the plugin version goes to 8.0.0.

*User note:* the first time V003 opens it reads V002's `settings.json` and turns its section targets into mapping
rows (on/off, mode, length, "all matches", drafting view, and the drain / WC / shower keywords). When V002 used
"one drafting view for all", that view is copied into every row. V002 keeps its own settings file and is unchanged.
Like V002, the drain row finds drains in **Pipe Accessories** and **Plumbing Fixtures**. Unlike V002, an element
can match several rows: a plumbing fixture called "Shower Drain …" now gets both a drain cut and a shower cut
(V002 gave it only the drain cut). Untick one in the Review, or change the shower row's keywords.

## [7.41.2] — 2026-11-28

### Fixed
- **Base and Nearest Level 1.1.1** — the window no longer fails to open with *"Set property
  'System.Windows.FrameworkElement.Style' threw an exception … '#FF14283F' is not a valid value for property
  'Style'"*. The Activity Log border used the `LogBackground` colour as its `Style`; it now uses the
  `BrushLogBg` brush like every other tool's log.
  *User note:* no behaviour change — the tool simply opens again.

## [7.41.1] — 2026-11-27

### Changed
- **Four buttons that wore another tool's icon now have their own.** Appearance only — every button keeps its
  position, label, internal name, tooltip text and behaviour.
  - **DWG Manager 3.2.1**, **DWG Statistics 5.2.1** and **Export DWG to Folder 4.3.1** were all drawing
    **DWG To DL(P)**'s picture. All four are stacked pulldowns on the **DWG Tools** panel and all render at 16 px
    there, so the panel showed the same icon four times over and only the labels told the tools apart.
    `Resources/Icons/SetupTools/DwgManager_16/32.png` (a drawing with a tick against it),
    `DwgStatistics_16/32.png` (a bar chart on the drawing) and
    `ExportDwgToFolder_16/32.png` (a drawing with an arrow leaving it).
  - **Automated Section Placer 3.2.1** was drawing **Sheet Placer**'s picture. The two sit one above the other in
    the **Sheet Create** stack, so they were identical bar their labels. The source even carried a
    `// TODO: swap for a dedicated icon` against it, which this removes.
    `Resources/Icons/SheetTools/AutomatedSectionPlacer_16/32.png` — a sheet with two views placed on it, each with
    its title line.
  - **DWG To DL(P)** and **Sheet Placer** keep the icons they had; they are the tools those pictures belong to.
  - Each follows the stack it sits in: a full-bleed `#2E6E91` tile, white for the drawing or sheet, `#F4A72C` for
    what that tool does to it. Each size is drawn as whole pixels at that size rather than shrunk from the other,
    so 16 px stays crisp — which is the size that actually shows, since all of these are stacked buttons.
  - **On style**, since the two categories differ. `SetupTools` is all tiles, 10 of 10, so the three DWG icons were
    an easy fit. `SheetTools` is split: the older Sheet Create stack (Scope Box, Sheet Placer, Rearrange) uses
    tiles, while the newer Sheet Edit and slide-out icons use navy line art on transparent. Section Placer takes
    the tile, because the three buttons in its own stack use one and they read as a set — not because the category
    agrees. Both styles already appear on that panel.
  - Ribbon previews: `Claude/Previews/SetupRibbon_Panels.html` (new) —
    https://claude.ai/artifact/Fp5BHCuCEZhd2DydgVvjgZ — and `Claude/Previews/SheetRibbon_Panels.html` —
    https://claude.ai/artifact/51UpNatmatwf6CvZcDFXRV

**User notes**
- Nothing about any of these tools changed except the picture on its button.
- One thing this does *not* fix: **EPS Stepped Insulation Layout 1.1.0** is in `ToolCatalog` and has a command
  class, but no ribbon button anywhere, so there is nothing to put an icon on and no way to run it from the
  ribbon. Where that button should go is a layout decision, not an icon one.

## [7.41.0] — 2026-11-27

### Added
- **Sheet Text Replace v1.4.0** (V001) — **it now works in a single view as well as on a sheet.** Until now the tool
  needed a sheet: the active sheet, or one picked from the sheet list. A view that is not on a sheet, or a view whose
  notes you want to change without touching the rest of the sheet, could not be reached.
  - **Started from a plan, section, elevation, detail, drafting view or legend**, the tool asks *"Work on the active
    view alone?"* before the window opens — **Yes** loads that one view, **No** opens the window with nothing picked
    so you can choose a sheet or another view, **Cancel** closes the tool. Started on a sheet there is no question:
    the sheet is loaded exactly as before. In a view that cannot hold text notes (a schedule, a 3D view) the window
    opens with nothing picked, also without a question.
  - **The picker lists sheets and views.** Sheets come first, ordered by number, then every view that can hold text
    notes, ordered by name and marked `View ·`. Its label is now **Sheet or view**, the card is **Scope & Views**, and
    the search box matches a sheet number, a sheet name or a view name. The scope can be changed at any time without
    reopening the tool.
  - In a single-view scope the **Views** list holds that one view, ticked. Its notes stay ticked even when the view is
    placed on sheets — the sheets are reported in the log instead (*"a change here shows on those sheets too"*),
    because the view was picked on purpose. On a sheet, views shown on **other** sheets still start unticked, as before.
  - A model with no sheets can now be used. Only a model with neither sheets nor text-capable views is refused.
  - Everything else is unchanged: the same preview and Found text area, Recent searches, one undoable transaction, and
    the same skip reasons (owned by another user, in a group, read-only model, changed since preview).
  - UI preview: https://claude.ai/artifact/LxxGnNzqsiadFD8vc2Htrc

User note: nothing you already do changes. The tool behaves exactly as before when you press the button on a sheet.
Pressed in a view, it now asks one Yes / No question first instead of opening with nothing picked.

## [7.40.0] — 2026-11-27

### Changed
- **Base and Nearest Level 1.1.0** — widened from a fixed Roofs / Floors / Walls list to **any level-based
  model element**, read in three tiers:
  - **Tier 1** — a level plus an offset measured *from that level*, so `Z = level elevation + offset` holds.
    All four parameters are written and the element can be re-hosted. Covers walls, floors, ceilings, roofs,
    structural columns and framing, MEP curves (ducts, pipes, conduit, cable tray), stairs, and families
    placed on a level.
  - **Tier 2** — the level is readable but "Offset from Host" is measured from the host face, not the level
    (doors, windows, face-hosted families). The two level **names** are written; the two offset slots are
    left **empty**, not zero. Never re-hosted.
  - **Tier 3** — a read-only Schedule Level with no offset. Same handling as Tier 2.
  - The element's own `LevelId` is now consulted first, with the parameter table as the fallback.
- **Categories** — the three fixed checkboxes became a searchable grid of whatever the load found, with
  per-category, per-tier counts and presets: *Roofs, Floors, Walls*, *All level-based*, *Structure*, *MEP*,
  *None*. The ticked set is remembered between sessions (settings version 2).
- **Parameter binding** — the four parameters are bound to the **ticked categories only**, not to every
  level-based category, so they do not appear on every element in the model. The New Parameter dialog shows
  that list instead of a fixed three.
- **Grid** — a new **Tier** column; Tier 2 and Tier 3 rows read `n/a` in the three numeric columns rather
  than showing a number the tool cannot justify.
- **Pre-checks** — check `e` gained a tier breakdown; check `g` states that only Tier 1 elements are
  eligible for re-host.
- **Re-host** — Tier 2 and Tier 3 are hard skips with no override tick, since the tool cannot work out
  where those elements would sit. Shape-edited, grouped, read-only and checked-out elements are skipped as
  before.

**User note:** the default scope is **unchanged** — the window still opens on Roofs, Floors and Walls, so the
same button does the same thing as 1.0.0. Widening is one click on a preset. Parameters written by 1.0.0 are
untouched, and extending a binding to more categories does not affect values already stored.

## [7.39.0] — 2026-11-27

### Added
- **Base and Nearest Level 1.0.0 (V001)** — new Coordination tool for **roofs, floors and walls only**.
  It reads each element's own level/offset pair (walls: Base Constraint + Base Offset; floors:
  Level + Height Offset From Level; footprint roofs: Base Level + Base Offset From Level; extrusion
  roofs: Reference Level + Offset), works out the element's real base elevation
  `Z = level elevation + offset`, finds the project level nearest that elevation, and writes both
  pairs to four parameters:
  - **1 Base level name** and **3 Nearest level name** — Text
  - **2 Base offset** and **4 Nearest offset** — **Length**, so schedules sort and total them
  - Each slot is picked from the project's instance parameters of the right type, or created as a
    shared instance parameter bound to Roofs, Floors and Walls (New Parameter… per slot).
  - **Nearest-level rule:** closest in either direction (default), closest at or below, or closest
    at or above. Ties go to the lower level. Candidate levels default to building-storey levels only
    (reference and T.O.S. levels left out); a tolerance in mm treats near-zero differences as zero.
  - **Pre-checks a–g** before anything is written: document, target parameters, category binding,
    levels, elements, worksharing, re-host readiness. A blocked check stops the run.
  - **Re-host to Nearest Level** — a separate, opt-in action behind its own confirmation dialog. It
    sets each element's level parameter first and its offset second, so the element's elevation does
    not change and nothing moves. It skips shape-edited floors and roofs (changing Level can reset
    their point edits; a tick in the dialog includes them), grouped elements, elements whose level
    parameter is read-only such as extrusion roofs, and elements checked out by another user.
    Everything runs in one transaction group assimilated into a single undo step, and the four
    parameters are refreshed in that same step so they never describe the old placement.
  - Existing values can be skipped or rewritten, with a per-row override in the grid; writing asks
    before it replaces anything.
  - Host model only; linked elements are never listed.

**User note:** nothing is written or moved until you press **Write Parameters** or
**Re-host to Nearest Level…**. Re-host changes the model; Write Parameters does not touch geometry.
Existing tools are unchanged — **Base Level to Parameter** stays at 1.4.1 and keeps writing its
single combined text value.

## [7.38.0] — 2026-11-27

### Added
- **EPS Stepped Insulation Layout 1.1.0** — enhancements:
  - **Grid offset:** shift the grid origin along the alignment edge (mm) to centre the layout or
    minimise cut pieces at the perimeter.
  - **Minimum cut size:** trimmed cells whose smallest dimension falls below a threshold (default
    100 mm) are skipped as impractical to install. Skipped count shown in the summary.
  - **CSV export:** Export the full panel schedule (serial, layer, row, column, position, height,
    area) to a CSV file for procurement.
  - **EPS_Serial shared parameter:** a dedicated shared parameter bound to the Roofs category replaces
    the previous use of Comments/Mark (those are still set for backward compatibility). The parameter
    file is created automatically under `%AppData%\Revit26_Plugin_Revised\EpsSteppedInsulationLayout\`.

**User note:** existing panels placed by v1.0.0 keep their Comments/Mark serials. The new EPS_Serial
parameter is added only to panels placed from this version onward.

## [7.37.0] — 2026-11-27

### Added
- **EPS Stepped Insulation Layout 1.0.0 (V001)** — new tool that fills a footprint roof area with stepped
  EPS insulation panels (flat roof elements in a 1200×1200 mm grid):
  - User selects a footprint roof with shape editing applied (sloped to drain).
  - Inputs slope as 1:X ratio or percentage.
  - Selects roof types for 100 mm base layer and 35 mm stepping layers (tool validates thickness).
  - Grid aligned to longest edge (user picks from edge list).
  - Drain detection from shape editing vertices (lowest elevation points).
  - Each cell gets a 100 mm base panel plus N × 35 mm layers based on distance from nearest drain.
  - Perimeter cells trimmed to roof boundary (counted as cut pieces).
  - Each panel gets a serial number (EPS_XXXX_B for base, EPS_XXXX_SNN for steps) in Comments and Mark.
  - Summary: panel counts per layer, full/cut cells, total area (m²), total volume (m³).

**User note:** the tool creates individual flat roof elements. For large roofs with many cells, placement
may take a few minutes. The roof must have shape editing enabled with sloped vertices before running.

## [7.36.1] — 2026-11-26

### Fixed
- **Reference Section Head Placer 15.3.0 (V015)** — the window took a long time to open, and to update after a change:
  - Each selected plan view is now searched for roofs once per scan (was three times: for the roof-type list, the
    roof count and Grid 2).
  - Linked doors, walls, plumbing fixtures and plumbing equipment far from every qualifying roof are skipped by a
    bounding-box filter in Revit before each one is checked.
  - **Boundary buffer**: Grids 2 and 3 update once typing pauses (about 0.4 s) instead of after every keystroke.

**User note:** results are unchanged; the same items are listed and placed. Clicking **Run** straight after editing
the boundary buffer applies the new value first. Settings are unchanged.

## [7.36.0] — 2026-11-26

### Changed
- **Sheet Align and Distribute 1.2.0 (V001)** — **Count the view title in the footprint** is now **off** by default:
  views are aligned on their viewport box alone, and the view title is ignored. Turn the toggle on (Current grid
  section) to align on box + title as before. **Reset to defaults** now turns it off.

**User note:** if you have used the tool before, your saved settings keep the choice they hold (usually on) until
you change the toggle or press Reset to defaults. Turning the title off also means overlap and margin checks no
longer see the title, so a long title can end up over a neighbouring view.

## [7.35.0] — 2026-11-26

### Added
- **Section Roof Detail Lines 1.2.0 (V001)** — search and select in every list and picker:
  - **Sections** list: a search box (section name or detail number). **Tick all** / **Untick all** now act on the
    sections the search shows.
  - **Roof line style** and **Wall line style**: type in the picker to narrow the list to the styles containing the
    text, then pick one. "default" finds the view's default style.
  - The element tree's search is unchanged.

**User note:** with no search typed, everything works as before. With a search typed, Tick all / Untick all leave
the hidden sections as they were, and a hidden ticked section is still drawn. Typing in a line-style picker never
changes the choice by itself: text that matches no style is dropped when the picker closes. Settings are unchanged.
The plugin version in the `.csproj` was 7.32.0, behind the last two CHANGELOG entries; it is now 7.35.0.

## [7.34.0] — 2026-11-25

### Changed
- **Wet Area Waterproofing 2.2.0 (V002)** — the window is now **six steps**, one open at a time; finished steps fold
  into one line with **Change** to reopen them:
  1. **Find rooms** — sources, wet keywords, levels, the rooms grid and its ticks.
  2. **Check outlines** — the ticked rooms whose outline did not close (or is only approximate), with the boundary
     repair settings and Refresh. **Skipped automatically** when every ticked room's outline closed.
  3. **Roof** — roof type, workset, offset, and **Create roofs** (was the "Roofs" run step in the footer).
  4. **Plans and sections** — plans, section targets, drafting views, section and callout settings, with **Create
     plans** and **Create sections** (were the "Plans" and "Reference sections" run steps).
  5. **Review** — new, below.
  6. **Run and report** — the result (was a pop-up card) and the Excel report settings and buttons.
  The footer shows **Back**, **Next**, **Run without review** (step 4) and **Create N items** (step 5).

### Added
- **Review step.** Before anything is created, a table lists, per room, the roof, the plan and every section the
  run would make, with what happens to each: *New*, *Replaces roof from run X*, *Kept, crop updated*, *Old view
  kept (you drew in it)*, or *Skipped: no floor drain found*. Untick any single row, for example one door, and the
  run leaves it out; unticking a plan also leaves out that room's sections. Filter chips (All, New, Replaces, Kept,
  Problems), a search box, and Tick all / Untick all. Nothing changes in the model until **Create**.
- **Run without review** in step 4 runs straight away, as the old **Run** button did.

**User note:** settings, tags and the report format are unchanged. Unticks in the Review are kept while the window
is open (going back and returning keeps them), not saved for the next session. An unticked section is not replaced by
the next one in the table order, so a room may get fewer than six. The "Save Excel report after run" option is now in
step 6.

## [7.33.0] — 2026-11-25

### Added
- **Auto Slope By Drain 7.4.0 (V007, single roof)** — the same **Default** list as Multi-Roof V013, above the
  detected-drains grid:
  - **Smallest per shape** (new, the default): in each shape group (Circle, Rectangle, Other) the openings of the
    smallest size are checked (both sides within ±1 mm; 100 x 200 and 200 x 100 match). Everything else starts unchecked.
  - **All circles**: the 7.3.0 rule (every circle checked, other shapes unchecked).
  Changing the list re-checks the drains and logs what was checked. Saved in `settings.json` (`DefaultDrainSelection`).

**User note:** the default selection changes. Up to 7.3.0 every circle was checked; now only the smallest openings of each
shape are, rectangles included. Pick **All circles** once to get the old behaviour back: it is remembered. Existing settings
files load unchanged. Changing the list replaces any ticks you set by hand.

## [7.32.0] — 2026-11-25

### Added
- **Auto Slope By Drain (Multi-Roof) 13.3.0 (V013)** — a **Default** list above the detected-drains grid picks which
  drains are checked when the window opens:
  - **Smallest per shape** (new, the default): in each shape group (Circle, Rectangle, Other) the openings of the
    smallest size are checked; openings count as the same size when both sides are within ±1 mm (a 100 x 200 and a
    200 x 100 opening match). Everything else starts unchecked.
  - **Circles ⌀ 90–110 mm**: the 13.2.0 rule.
  Changing the list re-checks the drains on every roof and logs what was checked. The choice is saved in
  `settings.v013.json` (`DefaultDrainSelection`).

**User note:** the default selection changes. Up to 13.2.0 only circles of ⌀ 90–110 mm were checked; now the smallest
openings of each shape are checked, rectangles included. To get the old behaviour, pick **Circles ⌀ 90–110 mm** once:
it is remembered. Existing settings files load unchanged. Changing the list replaces any ticks you set by hand.

## [7.31.0] — 2026-11-25

### Added
- **Wet Area Waterproofing 2.1.0 (V002)** — two more choices in each section target's **Mode** list:
  - **Section** creates a real section view along the cut line. It is as wide as the row's **Length**; a new
    **Section settings** block sets the section view type, scale (default 1:20), depth / far clip (500 mm) and
    the crop from 300 mm below the room's level to 1500 mm above it.
  - **Ref. Callout** places a reference callout that points to the row's drafting view, like Ref. Section does
    (same "Points to" search and picker panel). Its box is the cut line plus the callout crop margin.
- Excel report, **Sections** sheet: three columns appended at the end, **Mode**, **View made Id**, **View made**.
  The result card also counts the callout and section views a run created.

### Fixed
- **Wet Area Waterproofing 2.1.0** — **a second run added a second callout** for the same room. The cleanup
  before placing only looked at section markers, while a callout's tag is on its detail view. A run now removes
  the room's tagged markers and the callout / section views an earlier run made, then places them again. A view
  that holds elements drawn in it (dimensions, text, detail lines…) is kept and the room gets a warning, so your
  annotations are never deleted.

**User note:** Ref. Section and Callout work as before, and existing settings load unchanged (the new section
fields take their defaults). V001 opening the shared settings file ignores the new fields and, if it saves,
drops them back to the defaults. "Points to" is greyed out for Callout and Section rows (they make their own view).
The plugin version in the `.csproj` is set to 7.31.0: it had gone back to 7.26.5 on `main`.

## [7.30.0] — 2026-11-25

### Added
- **Wet Area Waterproofing 2.0.0 (V002)** — a new version next to V001 (1.2.5, unchanged). Same rooms, roofs,
  plans, sections and report; what changes is how drafting views are assigned in **4 · Section targets**:
  - **"Points to" is now a search box.** Type part of a drafting view's **name**, its **Title on Sheet**, the
    **sheet number**, the **sheet name** or the **bubble (detail) number**, and a list of matches drops down:
    each shows `sheet / bubble`, the view name, the title and the sheet name. ↑/↓ move, Enter or a click picks,
    Esc closes (a second Esc undoes the typing); ⏷ lists every drafting view. Words are combined, so
    `A-501 drain` finds the drain detail on sheet A-501. **`A-501/3`** means *sheet A-501, bubble 3*; typed and
    left as is, it is turned into that view's name, so it never becomes the name of a new view by mistake.
    Prefixes narrow a word to one field: `s:` sheet, `d:` bubble, `n:` view name, `t:` title on sheet.
    Under each box a line says where the view is (`A-501 / 3 · Wet area details`), *Not on a sheet*, or
    *New view: created at the run*. The box is greyed out for targets set to Callout (they make their own view).
  - **"Assign drafting views…"** opens a picker panel: every target on the left with what it points to, and a
    table of every drafting view on the right (**Sheet · Bubble · Sheet name · View name · Title on sheet**) with
    a search box and *All / On a sheet / Not on a sheet* chips. Pick a target, double-click a view (or Enter /
    **Assign**) and the next target is picked for you; **Use as new name** points the target to the typed text.
- **Ribbon:** the **Waterproofing** panel's large button is now a large pulldown, **Wet Area Waterproofing**:
  V002 first (its icon on the button), then V001.
- Unit tests `Tests/WetAreaWaterproofingV002.Tests` (V001's tests on V002's code, plus the search).

**User note:** nothing changes for V001. V002 reads and writes the same `settings.json` as V001 (the format is
unchanged: drafting views are still saved by name), uses the same Extensible Storage tag, so either version finds
and replaces the other's roofs, plans and markers, and writes the same Excel report. Bubble and sheet are read
when the window opens or on **Refresh**: a view placed on a sheet while the window is open shows up after Refresh.
A drafting view on no sheet can only be found by its name or title.

## [7.29.2] — 2026-11-23

### Fixed
- **Wet Area Waterproofing 1.2.5** — **"The roof could not be created: Value cannot be null."** Every room of a
  run failed with that one line, and the line said nothing about which value. It is Revit's own
  `ArgumentNullException` thrown with no parameter name from `NewFootPrintRoof`, which this add-in has met before
  (see `FloorsAndRoofFromLinkedRooms_V013/RoofCreationService.cs`). Four changes, in the order the roof is built:
  - **The roof type is checked again for each roof**, not only once before the run, and the check now asks for
    layers rather than just a compound structure. A type with none — a sloped glazing type, or one changed or
    deleted while the window was open — is reported as *"Roof type "X" has no layers, so Revit cannot make a
    footprint roof from it … Pick a basic roof type"* instead of being handed to Revit, which answers that case
    with the bare "Value cannot be null.".
  - **The model-curve mapping is handed to Revit ready-made** (`new ModelCurveArray()`), not as an empty
    `out _` slot. This is what the Revit SDK's own sample and this add-in's proven roof services do, and an
    empty slot is reported to make `NewFootPrintRoof` throw the same nameless `ArgumentNullException`.
  - **A room with holes is retried without them.** `NewFootPrintRoof` takes one flat `CurveArray` and has no
    documented support for inner loops, so a column or shaft inside a wet room could lose the whole roof. The
    attempt with the holes now runs in a sub-transaction; if Revit refuses it, the roof is made from the outer
    outline alone and the room gets a warning, *"Revit would not cut N hole(s) in the roof: the roof covers them"*.
  - **Anything Revit still refuses is explained.** The report row and the window now read, for example,
    `Value cannot be null. [ArgumentNullException; roof type "Generic - 400mm", 3 layer(s); level "L01";
    14 outline point(s), 1 hole(s)]`, and the full exception with its stack is written to
    `%AppData%\Revit26_Plugin_Revised\Logs\errors-<date>.log` — per-room failures never reached the log before.
    Failures of the plan-and-sections step are logged the same way.
  - `ToolGuard.Log(Type, Exception, note)` is new for this: it writes to the error log without the dialog
    `ToolGuard.Report` shows, for a failure the tool already reports in its own window.

**User notes**
- A room whose roof failed is reported, the run carries on with the other rooms, and nothing partial is left in
  the model, as before.
- If the error comes back, the message now names the exception, the roof type and its layer count, the level and
  the size of the outline — send that line, or the log file, on.
- A wet room with a column or a shaft in it now gets a roof that covers the opening, where it got no roof at all
  before. Cut the opening by hand where it matters; the run's warning says which rooms.
- No setting, label, button or report column changed.

## [7.29.1] — 2026-11-21

### Changed
- **Section Roof Detail Lines 1.1.1** — the **Section Lines** button has its own icons,
  `Resources/Icons/DetailLiner/SectionRoofDetailLines_16.png` and `_32.png`: a roof slab cut in section meeting a
  wall that carries on up past it, with an amber line running along the roof and turning up the wall face — what the
  tool draws.
  - It had borrowed Line Manager's 16 px icon and an unused 32 px one since it was added in 7.28.0, so on the Detail
    Lines panel it was hard to tell the two buttons apart.
  - The icons follow the style of the panel they sit on — a full-bleed `#2E6E91` tile, white glyph, warm accent —
    which is what 81 of the suite's 120 `_32.png` icons use, rather than the monochrome brief at the top of
    `Claude/LOGO PROMPT FOLDER/Icon_Prompts.md`, which describes a direction the shipped set never adopted. That is
    noted in both that file and `RIBBON_AND_ICONS.md`.
  - Each size is drawn as whole pixels at that size rather than downscaled from one master, so the 16 px version
    stays crisp instead of blurring.

**User notes**
- Appearance only. The button's position, its label, its internal name (`Btn_SectionRoofDetailLines_V001`), its
  tooltip text and everything the tool does are unchanged — only the picture on the button is new.

## [7.29.0] — 2026-11-21

### Added
- **Section Roof Detail Lines 1.1.0** — you now pick **which sides** get a line, rather than always getting the
  whole cut profile.
  - **Roofs — sides to draw**: four tick boxes, **Top**, **Bottom**, **Left** and **Right**, under the roof option.
    All four are ticked, which is the whole profile, so the tool draws exactly what 1.0.0 drew until you change it.
    Unticking the last one puts it back, because a roof part with no side chosen would draw nothing and say nothing.
    A line under the boxes reads back the choice ("Only the bottom edge(s) of each roof's cut"), and the run writes
    it to the log along with how many edges each side left out.
  - **Wall face to draw on**: four chips, **Nearer the roof** (the default, and what 1.0.0 did), **Both faces**,
    **Left** and **Right**. This replaces the **Line on both faces** tick box, which said the same thing in fewer
    words; a settings file from 1.0.0 with that box ticked opens on **Both faces**.
  - **A side is read from where the material is**, not from where the edge sits in the profile. For each edge a
    0.3 mm step either way is projected onto the cut face; whichever probe lands on the face is the solid side, so
    the other way is out, and that direction resolved against the view's up and right gives the side. So **Bottom**
    is the underside on a flat, sloped or stepped roof alike — where "the lowest edge" would not be — and the head
    of an opening the section passes through also reads as Bottom, since that is the surface you see from under it.

### Changed
- **Settings schema** for this tool goes to version 2: the four roof sides and the wall-face choice are added, and
  a version-1 file is migrated on load (its **both faces** flag is carried into the new choice) rather than
  rejected. An out-of-range or missing value still comes back as the old behaviour.

**User notes**
- Nothing about an existing run changes until you change a side: the defaults draw the whole roof profile and the
  wall face nearer the roof, exactly as 1.1.0's predecessor did.
- To get just a line under each roof — the common case — untick Top, Left and Right and leave **Bottom**.
- **Left** and **Right** are left and right *on screen in that section*, so a section looking the other way puts
  them the other way round. **Nearer the roof** is the choice that does not depend on which way the section faces.

## [7.28.0] — 2026-11-21

### Added
- **Section Roof Detail Lines 1.0.0** — a new tool on **Rafi_Pro_Docs › Detail Lines**, button **Section Lines**.
  Open a sheet; the tool lists every element the sheet's sections show, from the host model and from each loaded
  Revit link, then traces the cut profile of the roofs you tick and draws a line over the visible height of the
  walls beside them — in the sections themselves, because a detail line belongs to one view.
  - **What it lists.** The host model is read with Revit's own view visibility, so the crop, the far clip,
    visibility/graphics, view filters and anything hidden by hand all count. Revit offers no such query for a
    linked document, so a link is read by geometry instead: the section's crop box is brought into the link's
    coordinates and each element's bounding box tested against it. That test is deliberately generous — an element
    the view does not in fact show may be listed, and can be unticked, rather than a roof the user can see being
    dropped in silence. The list is a tree of source → category → family : type, with the instances and sections
    each type appears in; **List all to log** writes one line per element, ready for Copy All.
  - **What it draws.** A ticked roof gets its whole cut profile: the section is cut on the view's own plane
    (`BooleanOperationsUtils.CutWithHalfSpace`), and the face that leaves coplanar with it supplies the edge loops —
    outer loop and any opening alike — already in the plane a detail curve needs. A ticked wall gets one vertical
    line per face, over the wall's own height in the section held inside the crop, but only where its cut profile
    comes within the adjacency tolerance (default 50 mm) of a ticked roof's. Off by default, **Line on both faces**
    draws the far face as well as the near one.
  - **Scope of a run.** Every section on the active sheet is ticked, capped at 10; a section open on its own is
    offered by itself. A section owned by another user, or changed in central since the last reload, cannot be
    ticked, and says why. Roofs and walls are ticked to start with, so a first run needs no setting up.
  - **Safety.** The whole run — every section — is one transaction inside one transaction group, assimilated, so a
    single Ctrl+Z undoes it. An element whose geometry Revit will not read, or that the section shows without
    cutting, is reported and skipped; the rest still go in. A cancel (Esc or the Cancel button) rolls the group
    back, so no half-run is left in the model. **Leave out lines the view already has** is on by default, so
    running the tool twice does not stack duplicates.
  - Line style for the roof profile and for the wall lines are chosen separately; an empty choice keeps the view's
    default style, and a style the project no longer has falls back to it with a warning rather than failing.
    Choices are kept in `%AppData%\Revit26_Plugin_Revised\SectionRoofDetailLines\settings.json`, which carries a
    schema version.

### Changed
- **Ribbon** — the **Detail Lines** panel gains the **Section Lines** button beside the Line Manager dropdown. The
  three stacked dropdowns (From Links, Closed Loop, Line Dims), the Line Manager dropdown and every internal
  button name are unchanged.

**User notes**
- The lines go into the section views, not onto the sheet: that is where Revit keeps detail lines. Opening the
  sheet is only how the tool finds which sections to draw in.
- A wall line needs a roof. Wall lines are placed where a wall meets a ticked roof's cut profile, so a run with no
  roof ticked draws none and says so.
- A link whose display is set to "By linked view" rather than "By host view" may be listed a little more fully
  than the section draws it; untick what you do not want before running.

## [7.27.6] — 2026-11-21

### Changed
- **Wet Area Waterproofing 1.2.4** — the ribbon button's **tooltip** now says what the tool does. It still described
  the plan's cuts as "up to 6 reference sections … pointing to drafting views", which has been incomplete since
  1.2.0 added the per-target callout option. It now reads "up to 6 cuts (doors, drains, corners, fixtures) — each a
  reference section to a drafting view or a callout detail view".
  - The button, its internal name (`Btn_WetAreaWaterproofing_V001`), its panel (**Rafi_Pro_Floors › Waterproofing**)
    and its icons are unchanged. The tooltip's first line comes from `ToolCatalog`, so it already tracked the version.
  - The tool's entry in `README.md` is brought in line with the same wording.

**User notes**
- Hover text only. No tool behaviour, label or layout changed.

## [7.27.5] — 2026-11-21

### Changed
- **Wet Area Waterproofing 1.2.3** — the **Slab top** figure is shown as a **project elevation**, the same
  elevation Revit's Properties panel gives for that slab. It was a Revit internal elevation, which differs by
  the Project Base Point's elevation. In a model whose Project Base Point sits at 100 000 mm, a slab the grid
  called `Floor · +3.150` now reads `Floor · +103.150`, and the report's **Slab top** column writes `103150.0`
  in place of `3150.0`.
  - The figure the roof is built from has not moved. `Elevations.ProjectBaseOffsetFt` is read once per document
    and carried as `RoomRow.ProjectBaseOffsetMm`; only `RoomStatusRules` and `RunReport` add it, when they
    format the number. The slab search band, the item band and the roof's **Offset from Level** keep reading
    internal Z, because a difference between two elevations is the same in either base.
  - The report keeps the **Slab top** column's name and its position in the Rooms sheet.

**User notes**
- A model whose Project Base Point sits at elevation 0 shows exactly what it showed before: there the two bases
  are equal.
- Otherwise the grid's **Slab** column and the report's **Slab top** column now read higher (or lower) by the
  Project Base Point's elevation. Nothing in the model changes, and a run started before this update put its
  roofs at the same height as one started after it.
- A report kept from an earlier run holds internal elevations in that column. Compare **Slab top** figures only
  between reports from the same plugin version.

## [7.27.4] — 2026-11-21

### Fixed
- **Wet Area Waterproofing 1.2.2** — **elevations are all read from one base now.** Level heights came from
  `Level.ProjectElevation`, which is measured from the Project Base Point, while slab tops, element bounding
  boxes and the points handed back to Revit are in Revit's internal coordinates. The two differ by the Project
  Base Point's elevation, so in a model whose Project Base Point is not at elevation 0 the tool:
  - searched for the slab under a room in a 500 mm band around the wrong height, so it often reported
    **"No slab found under the room"** and fell back to the room's level;
  - set the roof's **Offset from Level** from a slab top and a level height measured from different bases, so a
    roof that did find its slab sat off by the Project Base Point's elevation;
  - matched doors, drains and fixtures to a room in a band around the wrong height, so section targets went
    missing;
  - placed reference sections and callouts at the wrong Z on the plan.
  - Every level height now comes from `Elevations.InternalZFt` (`Level.Elevation`), the one place the tool reads
    a level from. A model whose Project Base Point sits at elevation 0 is unaffected — there the two were equal.

**User notes**
- If your Project Base Point is not at elevation 0, roofs, plans and sections from earlier runs are at the wrong
  height, and rooms may have been reported as having no slab when they do. Re-run those rooms: the run replaces
  the roof it made for each one.
- The **Slab top** figure in the grid and the Excel report is unchanged — it was, and stays, a Revit internal
  elevation, so it can differ from the elevation Revit's Properties panel shows for the same slab.

## [7.27.3] — 2026-11-21

### Fixed
- **Wet Area Waterproofing 1.2.1** — two causes of **"The roof could not be created"**.
  - The **Roof type** list offered every roof type in the project, sloped glazing (curtain) types included.
    A footprint roof cannot be made from one, so Revit refused every room of the run. The list now shows
    only roof types a footprint roof can be made from (those with a compound structure); the run picks from
    the same set. A project with no such type now says so instead of failing room by room.
  - A room outline whose last point sat on its first one could end with a closing line shorter than Revit's
    short-curve tolerance, which Revit refuses. Trailing points on the first point are now all dropped, and
    an outline left with fewer than three is reported as too small, as before.

**User notes**
- If your saved roof type was a sloped glazing type, it is no longer in the list: press **Refresh** and pick
  a basic roof type. Runs that worked before are unaffected — the roofs they made used a basic roof type.
- Roofs already in the model are not touched.

## [7.27.2] — 2026-11-20

### Changed
- **Sheet Align & Distribute 1.1.2** — the four **Suggested layouts** buttons are now small chips in one row on
  top of the sheet preview, instead of large cards in the *Align and distribute* section. Each chip shows its rank,
  a short name, the number of moves and the largest move, plus an orange count when views overflow. Hover for the
  full breakdown. Clicking works as before: the chip loads its settings and the preview redraws, and Apply moves.

**User notes**
- Only the layout of the window changed; the settings and Apply behaviour are the same.

## [7.27.1] — 2026-11-20

### Fixed
- **Sheet Align & Distribute 1.1.1** — **Apply now moves the views.** Before, Apply re-read the sheet, planned it
  again, and moved nothing unless the new plan matched the preview's exactly. A re-read could differ from the
  preview even when the sheet had not changed. It then reported "The sheet changed since the preview" and
  committed no transaction.
  - Apply now moves exactly the plan you previewed. First it checks that every view it is about to move is still
    where the preview found it (within 0.5 mm), is still on the sheet and isn't owned by another user. After the
    commit it reads the sheet again and warns if any view is not where the plan put it.
  - The window now first reads the sheet with your saved "Count the view title in the footprint" setting, instead
    of always counting titles. Changing that tick now re-reads the sheet, so the preview and Apply measure views
    the same way.

**User notes**
- No settings or behaviour change beyond Apply working; still one Undo step.

## [7.27.0] — 2026-11-20

### Added
- **Sheet Align & Distribute 1.1.0** — **Suggested layouts**. Four buttons at the top of the *Align and
  distribute* section offer the best align and distribute combinations for the open sheet.
  - The tool test-plans all 144 combinations of row align, column align and the two distribute settings, keeping
    your other settings. Nothing is moved while it does this.
  - It drops plans blocked by an overlap and plans that move nothing. It ranks the rest by fewest overflowing views,
    then most views aligned, then least total travel, then smallest largest move. Combinations that end with the
    views in the same places are merged, so the four buttons always give four different results.
  - Each button shows a small sketch of where the views end up, the number of moves, the largest move, the views
    already in place and any overflow. A click loads that combination into the dropdowns and redraws the preview.
    Nothing moves until you press **Apply**.
  - The suggestions are worked out again on Refresh, after Apply, and when a margin, gap, tolerance, tick or limit
    changes. Picking a dropdown by hand doesn't re-rank them; it only moves the highlight.
- **Sheet Align & Distribute 1.1.0** — **place overflowing views anyway**. When some views overflow (they need
  more than the move limit, or their aligned position would cross the margins), Apply lists them and asks:
  **Yes** places them anyway, **No** places only the safe ones and leaves those where they are, **Cancel** moves
  nothing. Overlaps are still refused. The choice applies to that one Apply; the saved settings don't change.
  - Code: `Core/Services/LayoutSuggester.cs` (Revit-free ranking), `AlignPlanner.Suggest` / `PlaceAnyway`,
    `UI/ViewModels/SuggestionCardViewModel.cs`. 10 new unit tests in `Tests/SheetAlignDistribute.Tests` (93 in all).
  - UI preview: `Claude/Previews/SheetAlignDistribute_V001_Window.html` —
    https://claude.ai/artifact/NsXRE37noFmtgxFsf76cyq

**User notes**
- Behaviour change: before, Apply silently left overflowing views where they were. Now it asks first, and
  **No** gives the old result.
- The settings file is unchanged (still format version 1); no new settings were added.

## [7.26.5] — 2026-11-20

### Added
- **Wet Area Waterproofing 1.2.0** — per-target callout option. Each section target row can now
  independently be "Reference Section" (existing behaviour, points to a drafting view) or "Callout"
  (creates a cropped detail view on the plan via `ViewSection.CreateCallout`). New settings: detail
  view type, callout scale and callout crop margin. Report includes callout columns.

### Changed
- **Ribbon reorganised** — four tabs instead of five: `Rafi_Pro_Roof` (all roof panels),
  `Rafi_Pro_Floors` (floor tools + waterproofing), `Rafi_Pro_Model` (coordination, manage, setup),
  `Rafi_Pro_Docs` (views, sheets, tagging, detail lines).

**User notes**
- Existing settings files load unchanged; new callout fields default to Reference Section mode.
- The Waterproofing button moved from the Docs tab to the Floors tab.

## [7.26.4] — 2026-11-19

### Changed
- **Void Openings** — the Generate Void and opening-package engine from the `ccr-5831eed2-qc9usy` branch is now
  in the repository, ported onto the current 0.4.0 code. **Nothing is reachable from the tool yet**: no button or
  command calls it, the writer is not registered, and the Results tab still says Generate Void comes in a later
  version. This is groundwork for that phase, not the feature.
  - Added: the placement use case and Revit void writer, the void family builder/provider, the opening package
    builder and its file reader/writer, the Extensible Storage opening store, the reconciler and signature used to
    match openings across runs, and the job-id generator and Revit job queue.
  - `OpeningData` gains `InstanceUniqueId` and `ResultNote`, which the placement path records; `UnitsMm` gains
    scalar `ToMm` / `ToFeet` wrappers over its existing constant. Neither changes existing behaviour.

**User notes**
- No tool version changed and nothing looks or behaves differently. The plugin DLL is larger.
- The placement code writes to the model and **has never run in Revit**; it must be tested there before it is wired up.

## [7.26.3] — 2026-11-19

### Fixed
- **Auto Slope By Point (V033, V034), Auto Slope By Drain and DWG Statistics** — closing the window could leave a
  Revit event handler attached. Unsubscribing happens on the WPF thread, where Revit refuses it ("Revit is
  currently not within an API context"), so the handler now finishes the job itself the next time Revit calls it,
  which is inside an API context. From `claude/dreamy-volta-2uiyhg`.

### Changed
- **CLAUDE.md** — new robustness rule: Revit events need an API context. Never unsubscribe in a window's
  `Closing`/`Closed` handler or a ViewModel `Dispose`; set a flag there and let the event handler (or an
  `ExternalEvent`) do it.

**User notes**
- No tool version changed and nothing looks different; the tools just let go of their Revit event handlers cleanly.

## [7.26.2] — 2026-11-19

### Changed
- **Ribbon tooltips** — eleven buttons described their own build history ("V006 on the shared ToolWindowShell
  (log in body)") instead of what the tool does. They now say what the tool does: Detail Lines From Links,
  Detail Line Closed Loop, Auto Dim Detail Line, Floors And Roof From Linked Rooms (both versions), DWG To Lines,
  DWG To Detail Lines, Plan From Scope Box, Smart View To Sheet Placer, Automated Section Placer and Sheet Auto
  Rearrange. From `claude/blissful-pascal-5giafk`; the tooltips it would have changed on the Manage, Roof Tools
  and View Tools ribbons already carry descriptions in main, so those were left as they are.

**User notes**
- Tooltip text only. No button name, command or behaviour changed.

## [7.26.1] — 2026-11-18

### Fixed
- **Every tool with a progress strip** — a finished run could leave the strip showing the old progress bar or
  summary line. The cancel helper now hands `IsRunning`, `Progress` and `SummaryText` back to the tool's view
  model when it closes (re-reading each binding), instead of only `IsRunning`. "Cancelled by user." is still
  shown when a run was cancelled. From `claude/peaceful-volta-23jyz8`; the Sheet Text Replace 1.3.0 half of
  that branch arrived separately as plugin 7.25.0.

**User notes**
- No tool version changed; the progress strip just clears properly when a job ends.

## [7.26.0] — 2026-11-18

### Changed
- **Ribbon: floor tools have their own tab.** A new tab, **Rafi_Pro_Floors**, holds every floor panel, in workflow
  order: **Floor Create**, Floor Slope, Floor Points, Floor Lines, Floor Edit and Floor Views.
  - Floor Slope, Floor Points, Floor Lines and Floor Edit left **Rafi_Pro_MOds**, which now holds only roof panels
    (Roof Slope, Shape Points, Roof Tools).
  - Floor Views left **Rafi_Pro_Docs**.
  - The **Floor From Rooms** pulldown left the Roof Tools panel for the new **Floor Create** panel, the first on the
    Floors tab. Roof Tools now holds Creaser Adv, Roof Tag and Shape From Link.
  - No tool version changed; button internal names, commands and settings are unchanged.

User note: the floor buttons moved tabs. A Quick Access Toolbar item or keyboard shortcut you set on a floor button or
on Floor From Rooms may need to be re-added.

## [7.25.0] — 2026-11-18

### Added
- **Sheet Text Replace v1.3.0** (V001) — **the search is kept for next time.** Find, Replace with, Prefix, Suffix and
  the options (Match case, Whole word, Regex, Trim spaces) are saved when the window closes and after Apply, and filled
  in again when the tool opens, even after Revit is closed. They are saved in
  `%AppData%\Revit26_Plugin_Revised\SheetTextReplace\settings.json`.
  - **Recent ▾** button on the Find & Replace card: lists the last 10 searches (newest first). Click one to fill the
    boxes and options again; **Clear list** forgets them.
  - UI preview: https://claude.ai/artifact/YG54xny7e4NPvNbwUr7Uf4

### Fixed
- **Sheet Text Replace** — a second request sent before Revit ran the first (for example a quick double-click while a
  sheet was loading) replaced the first one, and the window could stay busy. Now the second request is refused with a
  message in the log.

User note: the first time you open 1.3.0 the boxes are empty, as before. From then on the tool opens with your last
search, and the preview shows its matches straight away. Nothing changes in the model until you press Apply.

## [7.24.0] — 2026-11-18

### Added
- **Bulk Delete v1.0.0** (V001, new tool) — new **Bulk Delete** item in the **Manage** panel's slide-out
  (Rafi_Pro_Docs2 tab), after Bulk Rename. It deletes many line styles, line patterns, arrowheads or fill patterns at once.
  - **What to delete** picks the kind; the grid lists each item with its details and what uses it (**Used By**),
    with a filter, **Select All**, **Select None** and **Select Unused**.
  - Nothing is ticked at first. Built-in items, items in use and items owned by another user are **Locked** and
    cannot be ticked.
  - **Delete** asks first, then removes every ticked row in one transaction (one Ctrl+Z). Each item is re-checked
    before it goes; one that was renamed, is now in use, or would take other elements with it is skipped and logged.
  - The log can be copied or exported.
  - UI preview: https://claude.ai/artifact/U7aFdtpoXJQhCYTZRx29Rg

User note: Delete Line Styles stays as it is; Bulk Delete is a separate tool that also covers line patterns,
arrowheads and fill patterns.

## [7.23.0] — 2026-11-18

Built as plugin 7.11.0 on its branch, and prepared as 7.21.0 and 7.22.0; each number was taken by
another tool before this landed, so it ships as 7.23.0.

### Annotation Overlap Detection 6.1.0 (V006)

#### Added
- **Options** card (fold-out, under Resolve Overlaps): every value the tool used to fix in code is now yours to set.
  The defaults are the 6.0.0 values, so nothing changes until you change an option.
  - **Minimum overlap (mm)**, default 0.00: overlaps no deeper than this on both axes are ignored (0 = any overlap, as before).
  - **Alignment tolerance (mm)**, default 0.10: used by the Aligned column.
  - **Direction**: Vertical (up / down, as before) or **Horizontal** (right / left). The mode buttons read
    Move Right / Move Left in horizontal mode, and By priority moves the lower-priority annotation sideways.
  - **Dimensions**: move the whole dimension (else its text, as before), move only the text, or never move dimensions.
  - **Re-check overlaps after each resolve** (on, as before). Off: the grid keeps its rows and shows each pair's status.
  - **Select the moved elements in Revit after a resolve** (off, as before).
  - **Zoom margin (%)**, default 10, and **Select the element when zooming to it** (on, as before).
  - **Restore defaults** puts every option back.
- Options are saved with the rest of the window settings (settings file version 3; version 2 files load unchanged).

#### Changed
- Same-priority choices read "Move the upper (or right-hand) one" / "Move the lower (or left-hand) one".
- Plugin `<Version>` in the `.csproj` brought in line with this changelog (it still read 7.8.0).

User note: nothing changes until you change an option. Values outside their range (for example a negative overlap)
show a message and the scan or resolve does not run.

## [7.22.0] — 2026-11-18

### Added
- **Plan Region Manager v1.2.0** (V001, new tool) — new large button **Plan Region Manager** on a new **View Manage**
  panel (Rafi_Pro_Docs tab), between View Place and View Rename. Open it in a floor, ceiling or structural plan (other
  views show a message). It lists the plan regions grouped **Visible** and **Hidden** (hidden individually, or because
  the Plan Region category is hidden), with view, level, view range and element id, and lets you:
  - **Hide** / **Unhide** the ticked regions in their views;
  - **Delete** them (confirmation first; Ctrl+Z undoes it; regions owned by another user in a workshared model are blocked);
  - **Delete All Hidden**: delete every hidden plan region in the current scope, after a confirmation that lists them;
  - **Restore Hidden**: unhide every plan region hidden in the current scope in one step;
  - **Show in Revit** (opens the region's view and selects the regions);
  - switch the scope between *This view only* and *All plan views*, filter, and copy the run log.
  - UI preview: https://claude.ai/artifact/C4WgkzsyjAMKMjGZKbMSr2

User note: a plan region belongs to one view, so *This view only* lists the regions of the view you opened the tool in.
Delete All Hidden and Restore Hidden ignore the ticks. Regions hidden only because the Plan Region category is hidden
stay hidden after Restore Hidden; turn the category back on in Visibility/Graphics.

## [7.21.0] — 2026-11-18

### Added
- **Split Roof v1.0.0** (V001, new tool) — new **Split Roof** button on the **Roof Edit** panel (Rafi_Pro_MOds2 tab),
  after Merge Roofs. Select one footprint roof and one or more straight detail or model lines, then split the roof into
  separate footprint roofs along those lines.
  - Each line is extended past its ends and cuts the whole roof; a line that does not cross it is ignored and listed in the window.
  - **Check** previews the pieces with their plan areas and warns about a piece with no sloped edge (it would be flat).
  - Every piece takes the roof's type, level and base offset, and each edge keeps the slope of the roof edge it came
    from. New edges along a cut are flat. Arcs are kept when possible, otherwise the pieces are created once more with
    straight segments.
  - All pieces are created in one transaction: if Revit rejects any, nothing is changed.
  - UI preview: https://claude.ai/artifact/SudsfmeNtNbRKpdfpHYRHA

User note: the original roof is kept unless you tick "Delete the original roof after splitting". Shape-editing points
and sub-elements are not copied to the pieces.

## [7.20.0] — 2026-11-18

Void Openings phases 3 and 4, developed as plugin 7.16.0 and 7.17.0 on their branch; those numbers were
taken by other tools in the meantime, so both phases land here under one version.

### Void Openings 0.4.0 (in development, phase 4 of 8)

#### Added
- **ANALYZE** button (bar under the tabs, always visible). It reads the ticked MEP categories of the MEP model and the
  ticked structural categories of the structural model, finds every place where an MEP element passes through a
  structural element, and sizes an opening for it from the clearance rules. Nothing in the model is changed.
  - Works with the active model or a Revit link on either side; moved and rotated links are read in the active
    model's coordinates.
  - Only structural elements near the MEP elements are read. Progress is shown next to the button and **Cancel**
    stops the run; the earlier results then stay.
  - The button is disabled, with the reason next to it, until both models are chosen and loaded, at least one category
    is ticked on each side and the OPENING CLEARANCE card has no error. Analyze uses the rules as shown, saved or not.
- **Results** tab with one row per clash: Clash ID, Status, structural model / category / element id, MEP model /
  category / element id, MEP size, opening Width, Height or Diameter, Depth, Clearance and a Note.
  - The checkbox approves a row (an opening will be generated for it in a later version). Rows start ticked; rows
    with status **Review** start unticked. Review means the MEP element starts or ends inside the structure, only
    its body (not its centreline) touches the structure, or it runs almost parallel to the face.
  - **Approve** and **Reject** work on the selected rows (several can be selected). A rejected row stays in the list
    and cannot be ticked until it is approved again.
  - **Zoom to** zooms the active plan, section or 3D view to the opening. **Highlight MEP** and **Highlight
    structure** select the element in Revit, also when it is in a link.
  - **Find** (clash id, element id, model, category, note) and **Show** (All, Approved, Not approved, To review,
    Rejected).
  - Elements that could not be analysed (for example a fitting with fewer than two connectors, or an element with no
    solid geometry) are counted under the table; **Copy list** copies them with the reason, ready for Excel.
  - Running Analyze again keeps the decisions made on clashes that are still there.
- Unit tests: `Tests/VoidOpenings.Tests/AnalyzeTests.cs`.

#### Changed
- The window has two tabs, **1 Setup** (the model panels and the OPENING CLEARANCE card, as before) and
  **2 Results**. The window switches to Results when an Analyze finishes.
- **Refresh** is disabled while Analyze runs.

User note: this version still changes nothing in the model; Generate Void comes in the next phase, and the results
are not stored: they are gone when the window closes. How fittings and accessories are read: straight-through ones
(couplings, valves, transitions) as one centreline between their two connectors, elbows and tees as lines from each
connector to the middle of the fitting. Curved pipes and ducts are split into short straight pieces. Pipe and conduit
sizes are the outside diameter.

### Void Openings 0.3.0 (in development, phase 3 of 8)

#### Added
- **OPENING CLEARANCE** card in the window, under the two model panels. All values are millimetres.
  - **Rules**: one row per MEP category and size range, with **Size from**, **Size to**, **Offset**, **Applies**
    (Each side: opening = size + 2 × offset; Total: opening = size + offset) and **Opening shape** (Auto, Circular,
    Rectangular). **+ Add rule** adds a row, **Delete** removes one. The first rule that fits an element is used; a
    fitting or accessory with no rule of its own uses its pipe, duct, tray or conduit rules.
  - An empty **Size from** means 0; an empty **Size to** means no upper limit. A decimal comma or point is accepted.
  - **Example** column: the rule worked out, for example "50 + 2 × 30 = 110 mm" (with **Round up to** applied).
  - **Check** column: "OK", or what is wrong with the row. Errors (a value that is not a number from 0 to 100000, a
    missing offset, Size from above Size to) block saving. Two rules of one category covering the same sizes give a
    warning and can still be saved.
  - Options: **Default offset** (used when no rule fits) with Each side / Total, **Overshoot**, **Round up to**,
    **Include insulation**, **Opening axis** (Perpendicular to structure / Follow MEP direction).
  - **Save rules** and **Revert**. Closing the window with unsaved changes asks whether to save them (Yes / No / Cancel).
- The rules and options are saved to `%AppData%\Revit26_Plugin_Revised\VoidOpenings\settings.json` (format version 1)
  and read back the next time the tool opens. A file that cannot be read is copied to `settings.corrupt-<time>.json`
  and the defaults are shown, with a message in the window.
- Unit tests: `Tests/VoidOpenings.Tests/ClearanceValidationTests.cs` and `SettingsTests.cs`.

#### Changed
- The window is taller (1000 × 820, minimum 900 × 640) to hold the new card.

User note: nothing in the model is changed by this version, and the rules are not applied to anything yet. Analyze,
which uses them, comes in the next phase. A first run starts with no rules, a default offset of 50 mm each side,
50 mm overshoot, no rounding, insulation included and openings perpendicular to the structure.

## [7.19.0] — 2026-11-18

### Added
- **Sheet View Arrange v1.5.0** (V001) — **Flow**, a fourth choice in the **Layout** block: the reading order can
  now wrap down columns instead of across rows. *Rows* (the default, unchanged) runs the order left to right and
  wraps down; *Columns* runs it top to bottom down a column and then across to the next. The order itself is still
  Detail Number in natural order — only the direction it runs changes.
  - Column flow swaps what the two placement choices do: **Across the width** places the columns across the width
    and **Down the height** places each column’s views down the height. A column wraps when the next view will not
    fit at the minimum row gap.
  - **Align views in row** becomes **Align views in column** in column flow: *Left line* (the default), *Right
    line* or *Centre line*, for columns that mix view widths.
  - *Auto* spreads a full column over the height and packs the short last column from the top at the gap the
    column before it used — the transpose of the short-last-row rule. **Last row** places that last column.
  - Left, right, top and bottom still mean the margins set in **Usable Area**. A view taller than the usable area,
    or columns needing more width than it has, blocks Apply with a report of what is short, as before.
  - UI preview: https://claude.ai/artifact/AzFk3MBeBCrh6uchnjqFrd

### Changed
- **Sheet View Arrange** — the Views grid follows the flow: in column flow its band column, that column’s filter
  and the **Rows** count read **Column** / **Columns**, and grouping by layout band groups by column (the group-by
  entry is now labelled "Layout row / column"). The settings file is format **version 4**: it gains `Flow` and
  `ColumnAlign`. Files from versions 1–3 load unchanged and both new fields default to the 1.4.0 behaviour
  (*Rows* / *Left line*), so an existing sheet arranges exactly as it did before.

## [7.18.0] — 2026-11-17

### Added
- **Sheet View Arrange v1.4.0** (V001) — the layout is no longer fixed. The **Spacing & Alignment** panel gains a
  **Layout** block with three choices, and the reading order (Detail Number, natural order) is never changed by any
  of them — only where the rows sit inside the usable area.
  - **Across the width:** *Auto* (full rows spread to the width, short last row per **Last row**), *Justify* (every
    row spread to the width, the last one included), *Left*, *Right* and *Centre* (packed at the minimum gap against
    the left margin, the right margin, or centred).
  - **Down the height:** *Auto* (rows spread to the full height), *Spread*, *Top*, *Bottom* and *Centre* (packed at
    the minimum row gap against the top margin, the bottom margin, or centred).
  - **Align views in row:** *Bottom line* (the default — view titles line up), *Top line* or *Centre line*, for rows
    that mix view heights.
  - Left, right, top and bottom mean the margins you set in **Usable Area**, so nothing crosses the title strip. An
    over-wide row or an over-tall block is still drawn from the left and top edges and still blocks Apply with a
    report of what is short.
  - UI preview: https://claude.ai/artifact/AzFk3MBeBCrh6uchnjqFrd

### Changed
- **Sheet View Arrange** — **Last row** now applies to the *Auto* width mode only (the other modes treat every row
  alike) and is greyed out otherwise. The settings file is format **version 3**: it gains `Horizontal`, `Vertical`
  and `RowAlign`. Version-1 and version-2 files load unchanged and every new field defaults to the pre-1.4.0
  behaviour (*Auto* / *Auto* / *Bottom line*), so an existing sheet arranges exactly as it did before.

## [7.17.0] — 2026-11-17

### Added
- **Sheet Align and Distribute v1.0.0** (V001, new tool) — new large button **Align & Distribute** on the
  **Sheet Edit** panel (Documents tab), after Text Replace. It tidies the sheet you have open, in place: it reads
  the rows and columns the views are *already* in, gives each row one shared edge and each column one shared edge,
  and moves nothing further than it has to. Nothing is re-ordered and no other sheet is read.
  - **Only the open sheet.** Run it from a sheet view; it collects that sheet's viewports (plans, sections,
    details, drafting views and legends) and, if you tick it on, its schedules. A viewport's footprint is its box
    united with its title, so the titles line up and a long title never sits over its neighbour.
  - **Margins read off the sheet.** The four margins are measured from the title block edge to the outermost view
    on each side, as the sheet stands, and rounded to 5 mm — so aligning keeps the margins you already drew. The
    horizontal and vertical gaps are measured the same way. Type in a box and the badge reads **Custom** and the
    sheet stops overwriting it; **Re-detect from this sheet** hands the margins back.
  - **Per-view margin.** Pick a view in the grid and give it its own clearance on each of its four sides,
    pre-filled with the clear space it currently has. It is added to the minimum gap around that view, so a
    crowded detail keeps its breathing room when a row is evened out. **Apply to all ticked** copies it across.
  - **Align.** Rows share their bottom edge by default, so viewport titles line up; columns share their left edge.
    Top, centre, right and **Least movement** (whichever of the three needs the least travel) are also available,
    and either axis can be turned off. The shared line is the **median** of that track's current edges, clamped
    inside the margins — a median so that one badly placed view cannot drag its whole row with it.
  - **Distribute** is **off** by default, which keeps every gap exactly as it is. **Even gaps** equalises the gaps
    inside a row without moving the row's outer edges; **Fit the margins** spreads it from one margin to the other.
  - **Movement limits.** A view within the **snap tolerance** (2 mm) of its line is left untouched. A view that
    would travel further than **Max move** (25 mm) is reported and left exactly where it is, rather than being
    dragged across the sheet in the name of alignment; set Max move to 0 for no limit, or switch to *move anyway*.
    Pinned views are moved and re-pinned, aligned views never cross the margins, and the run stops before doing
    anything if any two elements would end up overlapping.
  - **Before anything moves.** A live to-scale sheet preview shows where each element sits now, where it goes and
    which ones are over the limit; the grid lists the row, column, clearance, dX, dY and travel of every element,
    and **Copy report** puts the whole table on the clipboard. Views owned by another user or changed in central
    are listed but cannot be ticked.
  - All moves go in one transaction, so it is a single Undo step (**"Sheet Align & Distribute"**) and nothing is
    applied if a check fails. Settings are saved to
    `%AppData%\Revit26_Plugin_Revised\SheetAlignDistribute\settings.json` (format version 1).
  - The layout maths are Revit-free and unit tested: `Tests/SheetAlignDistribute.Tests`, 83 tests covering the row
    and column detection, the median line and its clamp, the distribute spread, the snap and move limits, the
    overlap check and the margin detection.
  - Icon: `Resources/Icons/SheetTools/SheetAlignDistribute_16/32.png` — three views of different widths flush to a
    green guide down the left and along the bottom, the margin corner the tool aligns them into. Each size is drawn
    on its own rather than shrunk from the other, so the small one stays crisp.
  - UI preview: `Claude/Previews/SheetAlignDistribute_V001_Window.html` —
    https://claude.ai/artifact/4CeaSWpnMoiZQ5KzcgBCTJ

**User notes**
- This is a third, different sheet tool; the other two are unchanged. **Rearrange** re-packs a sheet from scratch,
  so views change row, column and neighbour. **Arrange Views** re-orders by detail number into a reading table.
  **Align & Distribute** changes neither the order nor the grid — with the defaults, the only change to your sheet
  is the few millimetres each view needs to line up.
- Running it twice does nothing the second time: once a sheet is aligned, every view is inside the snap tolerance.
- The right margin is measured from where your views stop, which on a sheet with a title strip down the side is
  normally just inside the strip (so it reads 186 rather than 180 mm). Type the number you want if that matters.
- Schedules are listed but **not** ticked by default. Tick **Include schedules on the sheet** to align them too.

### Changed
- **Sheet View Arrange v1.3.1** — **Arrange Views** has its own icon instead of borrowing Rearrange's, which it had
  done since plugin 2.4.0. The two sit together in the Sheet Create slide-out and both render at 16 px there, so the
  buttons were identical apart from their labels. The new one shows four views in a reading table with the order
  running through them — across the top row, wrapping down to the left, across the bottom — which is what this tool
  does and the other two do not. `Resources/Icons/SheetTools/SheetViewArrange_16/32.png`.
  - Ribbon preview: `Claude/Previews/SheetRibbon_Panels.html` — https://claude.ai/artifact/51UpNatmatwf6CvZcDFXRV

**User notes**
- Icon only; the tool works exactly as before. Rearrange keeps the icon it had.

## [7.16.2] — 2026-11-17

### Changed
- **Align Spot Elevations v1.10.1** — **Quick Align Bends to Tag Vertical** has its own icon: a green vertical line
  with arrowheads through the bend points. Before, it reused the Bends to Tag icon, so the two looked the same in
  the Quick Align to Tag list. `Resources/Icons/Tagging/AlignSpotElevationsBendsToTagVertical_16/32.png`.

**User notes**
- Icon only; the button works as before.

## [7.16.1] — 2026-11-16

### Fixed
- **Wet Area Waterproofing v1.1.1** — the tool no longer stops with "Cannot change or check the contents or Current
  position of CollectionView while Refresh is being deferred" when the room list is refilled (after a run, after
  **Remove a run…**, or when a filter, the search box or **Group by** changes). The run itself had already finished;
  only the refresh of the room list failed. No change to what the tool creates.

## [7.16.0] — 2026-11-16

### Added
- **Align Spot Elevations v1.10.0** — new item **Quick Align Bends to Tag Vertical** in the **Quick Align to Tag**
  split button (Tagging panel), the column counterpart of Bends to Tag Horizontal. Select spot elevations, click it,
  then click one spot elevation: every selected leader bend point moves onto a vertical line through that tag's bend
  point (same X). The leader end and the text move with each bend. One Undo step. Icon:
  `Resources/Icons/Tagging/AlignSpotElevationsBendsToTagVertical_16/32.png`.

**User notes**
- The new button is always vertical. **Quick Align Bends to Tag** still uses the direction last chosen in the window,
  and neither fixed-direction button changes that saved direction.

## [7.15.0] — 2026-11-16

### Annotation Overlap Detection 7.0.0 (V007, new version next to V006)

#### Added
- **Keep clear of other annotations in the view** (Resolve Overlaps card, off by default): moving one pair apart no
  longer drops an annotation onto a third one.
  - Every annotation in the view counts as an obstacle, including types that are not ticked and pinned ones. Obstacles
    are never moved; they are kept clear of.
  - A moved annotation keeps going in the same direction past anything in its way, to the first free spot.
  - The pairs are checked again after each pass, up to 10 passes, so a later move cannot undo an earlier fix.
    A pair still overlapping after that is skipped ("still overlapping after 10 passes").
  - A skipped pair that had already moved in earlier passes is put back: its annotations stay where they were, and
    Status adds "(its moves were undone)". A move that would then land on one of them is taken back too. Moves of pairs
    that did separate are kept. The banner counts them: "N annotation(s) left in place because their pair could not be
    separated".
  - Before the run is saved, the real boxes are read back. A move that still lands on an annotation it did not overlap
    before is undone: the element stays where it was, and Status shows "Kept in place: 412893 would overlap 413020".
    The check repeats until it finds nothing; every good move is kept. Only when a move cannot be put back does the
    whole run roll back, so a new overlap is never saved.
- **Neighbour tolerance (mm)** (default 1.00): the least space kept between a moved annotation and any other
  annotation. Anything closer than this counts as in the way. The clear gap still sets the space to the partner.
- **Maximum move (mm)** (default 1000, in the same view units as the gap, so 10 mm on paper at 1:100; 0 = no limit):
  the furthest one annotation may move in a run, all its moves counted. A pair whose free spot is further away is
  skipped ("no free space within 1000 mm for 412907").
- Everything else is as in V006 (By priority, priority order, cross-type checking).
- Unit tests: `Tests/AnnotationOverlapDetection.Tests/ClearanceTests.cs`.

#### Changed
- V007 settings are saved to `%AppData%\Revit26_Plugin_Revised\AnnotationOverlapDetection\V007\settings.json`
  (version 3, adds `AvoidOthers`, `NeighbourToleranceMm` and `MaxMoveMm`). The first time, V007 starts from the V006 file (or the
  V005 file), so your mode, gap and priority order carry over.

### Ribbon
- The Overlaps pulldown lists V007 first, then V006. V005 left the pulldown (latest two versions only); its code stays.

**User note:** with the box unticked, V007 resolves exactly like V006. Tick it once and it is remembered. With it
ticked, a move can be longer than the overlap, because the annotation goes on past its neighbours. V006 and V005 are
unchanged.

## [7.14.0] — 2026-11-16

### Added
- **Align Spot Elevations v1.9.0** — new item **Quick Align Bends to Tag Horizontal** in the **Quick Align to Tag**
  split button (Tagging panel). Select spot elevations, click it, then click one spot elevation: every selected
  leader bend point (shoulder) moves onto a horizontal line through that tag's bend point (same Y). The leader end
  and the text move with each bend. One Undo step. Icon: `Resources/Icons/Tagging/AlignSpotElevationsBendsToTagHorizontal_16/32.png`.

**User notes**
- The new button is always horizontal. The existing **Quick Align Bends to Tag** still uses the direction last
  chosen in the window, and the new button does not change that saved direction.

## [7.13.1] — 2026-11-16

### Changed
- **Base Level to Parameter v1.4.1** — the **Activity Log** is collapsible and starts collapsed; its header shows the
  number of lines. Click the header to open it. Open / closed is remembered. An error opens it automatically.

**User notes**
- The log no longer shows on first open. Click *▸ Activity Log* to see it.

## [7.13.0] — 2026-11-16

### Added
- **Base Level to Parameter v1.4.0** — **New Parameter… → Categories** has a second option, **Only the selected
  categories**: a searchable grid of every model category that takes parameters (tick, Category, Ticked elements),
  with a *Ticked only* filter and *Ticked elements* / *Select shown* / *Clear shown* buttons. The new parameter is
  bound to the ticked categories only, including categories with no ticked element yet.
  - Ticked elements of categories left out are skipped (“Skipped · category not selected for the new parameter”);
    pre-check **d · Categories** warns about them, and is Blocked when no ticked element is left.

### Changed
- **Base Level to Parameter** — the **Target parameter** and **Pre-checks** cards are expandable. A collapsed card
  shows the target name or the pre-check summary (with Re-check). Open / closed is remembered (settings version 3).
- Plugin version in the `.csproj` set to 7.13.0 (it still read 7.8.0 after the 7.9.0–7.12.0 releases).

**User notes**
- The default binding is unchanged: a new parameter is bound to the categories of the ticked elements unless you
  choose *Only the selected categories*.
- The category choice applies when the parameter is created. A later run with that parameter as the target still adds
  the ticked elements' missing categories to its binding, as for any existing parameter.

## [7.12.0] — 2026-11-15

### Added
- **Wet Area Waterproofing v1.1.0** — part B: plans and detail references.
  - **Plans:** a floor plan per ticked room, cropped to the room plus a margin (500 mm), with the plan type, view
    template, scale (1:100) and name pattern you pick. A room that already has a plan from an earlier run keeps it
    (your annotations stay); only its crop is refreshed.
  - **Section targets:** up to 6 reference sections per room, placed on the room's plan: full room (horizontal and
    vertical), door / threshold, floor drain, wall corner, WC / closet, shower / bath, wall–floor. Per target: one
    section at the match nearest the room centre, or one for every match; the cut length; the order (rows higher up win
    when a room would get more than six). A target with no match in a room is skipped and reported.
  - **Drafting views:** all targets point to one drafting view, or each target to its own. Pick an existing view or
    type a new name; a view that does not exist is created.
  - **Search targets in:** the host model and every loaded link, each with Doors, Plumbing Fixtures and Pipe
    Accessories, tickable, with counts. Drains, WCs and showers are recognised by editable keywords.
  - **Run steps:** Roofs, Plans and Reference sections can be run together or separately.
  - Room grid: new columns Doors, Drains, Fixtures, Sections and Plan.
  - Excel report: new **Sections** sheet (marker, target, element cut, plan, drafting view, cut line); the Rooms
    sheet gains *Plan view Id*, *Plan view* and *Sections* at the end.
  - **Remove a run…** now also deletes the run's plans and section markers.

### Changed
- **Wet Area Waterproofing** — wet-room and fixture keywords may now have several words ("powder room") or dots ("w.c.").

**User notes**
- A run now also creates plans and sections. Untick *Plans* and *Reference sections* under *Run steps* to create
  roofs only, as in 1.0.0.
- *Remove a run* never deletes drafting views, because they may hold details you have drawn.
- Reference sections show the detail number of the drafting view they point to; they cannot be named one by one.
- Grouping close rooms into one plan, sheets and the print set are part C and are not in this release.

## [7.11.0] — 2026-11-14

### Added
- **Wet Area Waterproofing v1.0.0** (new tool, on its own new **Waterproofing** ribbon panel after Sheet Edit) — part A of three.
  - Lists the rooms of the host model and of the loaded links and marks the wet ones by room-name keywords
    (toilet, wc, bath, shower, kitchen, pantry, laundry, wash, balcony; editable). A keyword must start a word, so
    "Washroom" matches *wash* and "Dishwasher" does not.
  - Room grid: level buttons with room counts (click to show or hide, Ctrl+click to show only that level), a filter
    on every column (tick list, "contains", or an area range), search across all columns, multi-column sort
    (Shift+click), grouping by level, source or keyword, a column chooser, and Tick visible / Untick visible / Invert.
    Filters, sort, column order and widths are remembered.
  - Creates a roof of the picked type from each ticked room's outline, on top of the slab under the room (host model
    first, then the room's link, then other links); with no slab it uses the room's level plus the offset and says so.
    New roofs go on the workset you pick. The whole run is one Undo step.
  - Outline repair when a room's boundary does not close: other boundary location, clean, merge, snap small gaps
    (5 mm), bridge larger gaps (50 mm), remove overlaps, the room's 3D shape, leave out a hole that will not close,
    and (off by default) an approximate hull. Every repair is shown in the grid, the log and the report.
  - Area check: an outline that differs from the room area by more than ± 2 % still gets its roof and is flagged
    in the grid, in the bar above Run, in the result card, in the log and in the report.
  - Rooms or slabs checked out by another user are skipped and reported.
  - Run again on the same room and its roof is replaced (found by the run ID in the roof's Comments).
    **Remove a run…** deletes everything an earlier run created.
  - Excel report after every run (Summary, Rooms, Boundary repair, Issues) in
    `%AppData%\Revit26_Plugin_Revised\WetAreaWaterproofing\Reports` (folder can be changed); **Export now** saves it again.

### Changed
- Plugin version in `Revit26_Plugin_Revised.csproj` brought in line with this changelog (it still read 7.8.0).

**User notes**
- Curved room boundaries are drawn as short straight edges in the roof outline.
- The roof's **Comments** hold `WP|run|room…`. Do not edit them: re-runs and *Remove a run* rely on them.
- Rooms that are not wet show **Not checked**: their outline and slab are only read when you run them, which keeps
  the list fast on large models.
- A room that already has a roof from an earlier run starts unticked; tick it to replace the roof.
- Plans, detail sections, sheets and the print set are parts B and C and are not in this release.

## [7.10.1] — 2026-11-14

### Changed
- **Base Level to Parameter v1.3.1** — the ribbon tooltip now says that values already in the parameter can be
  skipped, rewritten, or cleared so only the new values remain. No change in behaviour.

## [7.10.0] — 2026-11-14

### Added
- **Base Level to Parameter v1.3.0** — third *Existing values* option, **Clear old values, write only new values**:
  every ticked element ends up with only its new value. Different values are rewritten whatever the row's
  *If value exists* choice says (the column and its Skip / Rewrite / Reset buttons are disabled in this mode), and the
  old value of an element with no base level is cleared (emptied). The *Rewrite existing values?* dialog lists the
  values to clear as “(cleared)”; cleared rows show *Assigned · cleared value* and are logged. *Has Value* now also
  counts elements with an old value but no base level.

**User note:** Skip is still the default and the new option is not remembered, so nothing is cleared unless you pick
it. Only ticked elements are touched; elements owned by another user, read-only, in groups or out of date are still
skipped. *Skip these* in the dialog keeps every old value, including the ones that would have been cleared.

## [7.9.0] — 2026-11-14

### Added
- **Base Level to Parameter v1.2.0** — choose what happens when an element already has a different value in the
  target parameter:
  - **Existing values: Skip / Rewrite** in the Target parameter card (replaces the *Overwrite existing values*
    checkbox; Skip is still the default and is not remembered).
  - **If value exists** column in the grid: each element with a different existing value can follow the default
    or be set to its own *Skip* or *Rewrite*. The **Skip / Rewrite / Reset** buttons above the grid set it for the
    highlighted rows (or every shown row when none is highlighted).
  - **Has Value** tile: counts the ticked elements with a different existing value and filters the grid to them.
  - **Rewrite existing values?** dialog: Run lists the values it would replace and asks *Rewrite* / *Skip these* /
    *Cancel* before changing anything.
  - Every rewritten value is logged (old → new); rewritten rows show *Assigned · rewrote value*.

**User note:** nothing changes unless you choose Rewrite (for all rows or single rows); an element whose value
already equals the new value is still *Up to date* and is never rewritten. Run now asks once before it replaces
existing values.

## [7.8.0] — 2026-11-14

### Added
- **Workset Memory v1.1.0**, **Link Memory v2.2.0 (V002)** and **Link Memory v1.1.0 (V001, classic)** — the window
  options are remembered between Revit sessions: *Restore active workset* (WS Memory); the marks to follow, link
  kinds, *Unload unused* and *Reload used* (Link Memory V002); *Unload* and *Reload loaded* (Link Memory V001).
  They are kept in `%AppData%\Revit26_Plugin_Revised\WorksetMemory\settings.json` and
  `...\LinkMemory\settings_v002.json` / `settings_v001.json`. With no settings file the defaults are as before.

### Fixed
- **Workset Memory**, **Link Memory V002** and **Link Memory V001** — saved sets could be lost when two Revit
  sessions were open: each window kept its own copy of the memory file and wrote the whole copy back, so the
  last window to save erased what the other session had saved meanwhile. Every save (remember, overwrite,
  update, rename, delete, and V002's one-time import of the V001 sets) now re-reads the file and changes only
  that set, with a lock so two sessions never write at the same time.
- **Workset Memory**, **Link Memory** — a memory file that was briefly locked (antivirus, OneDrive / roaming
  profile sync, another Revit session saving) was treated as corrupt: it was renamed aside, the window showed
  no sets, and if the rename also failed the next save replaced the file with only the new set. A busy file is
  now tried again for about a second; if it still can't be read the window says so, the file is not touched,
  and saving refuses instead of overwriting it. Files whose content is invalid are still kept aside as before.
- **Workset Memory** — the local copy saved with a model was only updated by *Remember* / *Overwrite*, so after
  a new local copy was made, opening the model from WS Memory with no model open went to the old (or deleted)
  file. The window now stores the open model's current local copy each time it opens. If a saved local copy is
  missing, the message names the central model and says to create a new local from it. A model already open in
  another window is reopened from where it is open now. Revit Server central models no longer fail the
  "file not found" check.
- **Workset Memory** — if the placeholder project can't be opened (for example another Revit session is reloading
  at the same moment), a clear message is shown and the model is left open, instead of the standard error dialog.

**User note:** saved sets, memories and their files are unchanged and load as before. A `memory*.json.lock`
file now sits next to each memory file; it is empty and can be ignored. When a local copy saved with a WS
Memory set no longer exists, reload stops with a message (no new local is created automatically).

## [7.7.0] — 2026-11-14

### Smart View To Sheet Placer 224.3.0

#### Fixed
- **A sheet that fails partway is removed again.** Before, the sheet and the viewports already on it stayed in the model although the run reported them as failed. The other sheets of the run are kept, and the counts and the "Created" status now match the model.
- **Views marked Overflow are no longer placed without asking.** Place Views shows a Yes / No question when any view is flagged Overflow (default No).
- **View size on the sheet** is now read from the view's own paper-space outline instead of crop box ÷ scale, so views without a crop are sized as Revit draws them. Crop box ÷ scale stays as the fallback. After placing, any view whose real size differs from the estimate by more than 2 mm is listed in the log as a warning.
- **The view list only offers views that can go on a sheet.** Sheets, schedules and reports are left out (the log says how many).
- **Views already on a sheet** (legends excepted) are left out of the packing, so they no longer leave empty slots on the new sheets. The log names them.

#### Added
- **Title space (mm)** on the Titleblock card: height kept free below every view for its viewport title. Default 0 = none, the earlier behaviour.
- **On Sheet** column in the view list: "Yes – skipped" for a view already on a sheet, "Yes – reusable" for a legend already on a sheet.

User note: view sizes can differ slightly from 224.2.0, so the same selection may pack differently. Selected views that are already on a sheet are now left out before packing instead of being skipped at the end. The settings file gains `LastTitleSpaceMm`; older files load unchanged.

## [7.6.0] — 2026-11-14

### Base Level to Parameter 1.1.0 (V001)

#### Added
- **Value format** in the Target parameter card: *Level name only*, or *Level name + offset* with a pattern:
  `Level 02 (+450)` (default, as before), `Level 02 +450`, `Level 02 (+450 mm)`, `Level 02 / +450`, `Level 02 [+450]`,
  `Level 02, Offset +450`, `Level 02 (+450)` without "(0)" for a zero offset, or **Custom…** with the tokens
  `{Level}` and `{Offset}` (an invalid custom pattern blocks Run through a new check "f · Value format").
  The New Value column and a sample line update at once. The chosen format is remembered.
- **Up to date**: an element that already holds the new value is shown as "Up to date" and is never rewritten
  (new Up to Date tile; counted as skipped in the run summary).
- New Value is green when it differs from the current value and grey when it is the same; **Changed only** filter.
- The metric tiles are clickable: they filter the grid to Checked, Ready, Up to date, Warnings or Blocked rows.
- **Select in Revit** and **Zoom to** for the highlighted grid rows; **Load Selection** lists the current Revit selection.
- **Tick all / Untick all** in each category header; the Base Level cell's tooltip shows which parameters it was read from.

User note: with the default format nothing changes in what is written. Settings files from 1.0.x load as before
(format "Level 02 (+450)"); the settings file is now version 2.

## [7.5.0] — 2026-11-14

### Annotation Overlap Report 1.0.0 (V001, new tool)

#### Added
- New **Overlap Report** button on the Manage panel (Documents 2 tab), under the Overlaps pulldown.
- Lists every pair of overlapping annotations on the **active view** or on a **chosen batch of views and sheets**.
  A sheet is checked through the annotations on it and each view placed on it.
- The type list shows **every annotation type found** in the scope with its count (all tags, text notes,
  dimensions, spot elevations / coordinates / slopes, generic annotations, keynote and revision tags and so on).
  Untick a type to leave it out.
- **Also check overlaps between different types** (on by default), so a door tag over a text note is found.
- Results are grouped by view and show both annotations, their element IDs and the overlap in millimetres on
  paper (how far one annotation sits inside the other). **Show** filters the list by type and by view.
- **Zoom to pair** (or double-click a row) opens the view, zooms to both annotations and selects them.
- **Export to Excel** saves the pairs shown to an .xlsx file: sheet "Overlaps" (Sheet, View, Scale, Type A, Text A,
  ID A, Type B, Text B, ID B, Overlap (mm)) and sheet "Run info" (tool version, format version 1, counts, skipped views).
- Options are saved to `%AppData%\Revit26_Plugin_Revised\AnnotationOverlapReport\settings.json` (version 1).

User notes:
- The tool only reports. It never moves anything; use Annotation Overlap Detection V006 to move annotations apart.
- Grids, levels, section / elevation / callout marks and view titles are listed greyed out as "coming in 1.1" and are
  not checked yet, because Revit's box for them covers the whole line, not just the head.
- Boxes are Revit's bounding boxes: a tag's box includes its leader and a dimension's box includes its witness
  lines, so two crossing dimension strings are reported as an overlap.
- Annotations inside linked models are not checked. Overlaps between two different viewports on a sheet are not checked.
## [7.4.0] — 2026-11-14

### Roof Slope Builder 2.0.0 (V002) — new version, V001 kept

The Roof Slope Builder button on the Roof Slope panel is now a dropdown: **Roof Slope Builder V002** first, V001 below it.
V002 has its own icon (two drains with the ridge line between them).

#### Added
- New tab **5 - Ridges**:
  - **Draw ridge lines in the active plan view**: the lines between drains (watershed mode) or the saddle crests
    (saddle mode). Draw them as **Detail line** (pick a line style) or **Line-based detail family** (pick a
    family type; only line-based detail families are listed).
  - **Mark ridge points with detail circles** (diameter in mm): the ends and meeting points of the ridges and the
    points along them at the ridge point spacing.
- **Find ridges only** button next to Apply: draws the ridges and leaves the roofs unchanged, to check the layout
  before sloping. Needs a plan view and at least one of the two options ticked.
- With **Apply**, the ridges are drawn in the same step as the slope; one Undo removes both.
- The end-of-run report counts ridge detail lines, family instances, fallback lines and circles per roof.

#### Fallbacks (nothing stops the run)
- Family type not loaded, not line-based or not activatable: every ridge is drawn as a detail line.
- A family placement Revit refuses: that ridge piece is drawn as a detail line instead, and counted.
- Line style missing or refused: Thin Lines, then Revit's default line style.
- Not a plan view: ridges are not drawn (Apply still slopes the roofs); the window says so and Find ridges only is
  disabled.
- Pieces shorter than Revit allows are left out and counted.

User note: V002 keeps its options in `settings_v002.json`. The first time it runs it copies your V001 options; the
V001 file is not changed, so V001 keeps its own. Ridge drawing is off until you tick it, so V002 slopes roofs exactly as
V001 does by default. V001 (1.1.0) is unchanged and stays in the dropdown.

## [7.3.0] — 2026-11-14

### Roof Slope Builder 1.1.0 (V001) — new tool

Its own large button on the Roof Slope panel, after the By Point / By Drain / Points & Slope stack, with its own icon.

#### Added
- **Roof Slope Builder**: one command that adds shape points and slopes every selected footprint roof to its drains.
  Points: corners of non-drain openings, perpendicular feet from each drain onto the boundary and the ridges, points
  along ridges between drains, and points along arcs and splines. Ridges are watershed lines (level deck, falls to each
  drain) or saddles (diamond crickets). One transaction per roof, one Undo for the whole run.
- Options are remembered between runs in `%AppData%\Revit26_Plugin_Revised\RoofSlopeBuilder\settings.json`
  (versioned file; an unreadable file is kept aside and the defaults are used).
- The drains grid shows each opening's centre (X, Y in metres) so you can find it in the model.
- Roofs whose type has no Variable layer are flagged in the roof list ("the whole roof will tilt").

#### Changed (from the 1.0.0 draft received for review, never released)
- Heights are measured from each drain's **outline**, not from a circle round its centre. On square or long drains the
  draft left a flat zone next to the drain (up to ~230 mm wide beside a 600 x 150 mm drain).
- Every number is checked on Apply; a wrong entry is named instead of being silently replaced by the default.
  "1,5" still reads as 1.5; "1,500.0" style input is refused.
- Ticking or unticking a roof now updates the drains grid straight away (the draft read the tick before it changed).
- Roofs are checked before the window opens and listed when left out: read-only model, in a group, slope-defining
  edges, no shape editing, borrowed by another user (workshared). Non-roof elements in the selection are counted.
- When no roof succeeds, the whole run is rolled back (no empty Undo entry). A roof whose commit Revit refuses is
  reported as skipped. Rejected split lines are counted in the report.
- Runs through `ToolGuard`; unexpected errors go to `%AppData%\Revit26_Plugin_Revised\Logs`.

User note: new tool, no existing behaviour changes. The draft's README asked for the namespace
`Revit26_Plugin.RoofSlopeBuilder_V001`; in the plugin it is `Revit26_Plugin_Revised.RoofSlopeBuilder.V001`.

## [7.2.1] — 2026-11-13

### Base Level to Parameter 1.0.1 (V001)

#### Added
- Pre-check c blocks a new parameter whose name is in the shared parameter file more than once (also checked in the
  New Parameter dialog).
- Pre-check c blocks a new parameter whose GUID in the shared parameter file is already used in the project by a
  parameter with another name. Before, Run stopped with an error and rolled back in both cases.

#### Changed
- A new parameter now goes under **Data** in the Properties palette (was Identity Data).

User note: parameters created with 1.0.0 stay under Identity Data; only new ones go under Data.

## [7.2.0] — 2026-11-13

### Base Level to Parameter 1.0.0 (V001, new tool)

#### Added
- New **Base Level to Parameter** button on the Coordination panel (Documents 2 tab), after Void Openings.
- Writes each element's base level and base offset to a text instance parameter as "Level 02 (+450)". The offset is
  in millimetres, signed, rounded to whole millimetres; zero is "(0)".
- Lists the model elements visible in the active view when it opens (host model only, never linked elements).
  **Load All Model Elements** lists the whole host model; **Load Active View** goes back to the active view.
- **Load Base Level** reads the level and offset of the ticked rows: walls (Base Constraint + Base Offset), columns
  (Base Level + Base Offset), floors (Level + Height Offset From Level), roofs (Base Level + Base Offset From Level,
  or Reference Level + Offset for extrusion roofs), MEP curves (Reference Level + Offset) and families (Level or
  Schedule Level + Offset from Host). Elements with no base level are skipped and logged as a warning.
- Target parameter: pick a project parameter in a searchable list, or define a new one with **New Parameter…**
  (shared, instance, Text, Identity Data, name up to 25 characters, bound to the categories of the ticked elements).
  A new parameter is created only when you press Run.
- Pre-checks a–e (name, already in project, shared parameter file, categories, document and elements), each shown as
  Pass / Warning / Blocked, with the summary "X ready | Y warnings | Z blocked" (counts of ticked elements). Run is
  enabled only when nothing is blocked.
- **Overwrite existing values** (off by default: elements that already have a value are skipped).
- Metrics (Elements Listed, Checked, Ready, Warnings, Blocked), a grid grouped by category with collapsible groups,
  filter, Select All / Select None on the rows the filter shows, sortable columns, and an activity log with Copy All /
  Copy Selected. The window stays open after a run and shows "X assigned | Y skipped | Z failed".

User note: a run is one transaction ("Base Level to Parameter"); Ctrl+Z undoes it, and Esc / Cancel during the run
rolls it back, including the parameter's creation or new categories. Only a new parameter's entry in the shared
parameter file stays (a file cannot be rolled back).
A new parameter is created with "values can vary by group instance" switched on, so elements inside model groups
can get their own value; for an existing parameter that does not allow this, grouped elements are skipped. Elements
owned by another user or changed in central are skipped.

## [7.1.2] — 2026-11-13

### Schedule Export / Import 7.2.1 (V007)

#### Fixed
- Export no longer shows Revit family warnings such as "Can't create sweep" and "Line is too short" ("An error occurred
  in family … and was automatically resolved"). They came up when the schedule had calculated, combined or room columns.
- If Revit raises such warnings during export, the tool log now has one line with the count and the first message.

User note: to read calculated columns the export tags each element's Comments in a transaction that is always rolled
back. That makes Revit rebuild each element, and a family whose geometry is already faulty (for example a very short
beam) raises its warning again. The warnings were left on screen although nothing was kept. They are now discarded with
the rolled-back transaction. The model is not changed by export, before or after this fix, and the Excel file is the
same. The faulty family instances are still faulty; fix them in the family or on the element.

## [7.1.1] — 2026-11-13

### Sheet Auto Rearrange 30.0.1 (V030), 29.0.2 (V029), 28.2.2 (V028)

#### Fixed
- After Run finished, the progress bar in the status strip kept running ("processing") although the views were
  already placed. It now stops when the run ends.

User note: the cause was in the shared Esc / Cancel handling (`Shared/Services/ToolCancellation.cs`), which put the
window back into its "running" state after the tool had already reported it was done. The fix is in that shared code,
so any other tool window that showed a progress bar stuck after a finished run is fixed too. No tool behaves
differently otherwise.

## [7.1.0] — 2026-11-13

### Sheet Auto Rearrange 30.0.0 (V030, new version)

#### Added
- New **Rearrange V030** entry at the top of the Rearrange dropdown (Sheet Create slide-out), with a redesigned window.
- **Live sheet preview** is now the centre of the window. It draws the sheet outline, the usable area (dashed green)
  and every ticked view with its name. Views that do not fit are red, below the sheet.
- **Quick layout** buttons: Pack, Rows, Table, Spread. One click sets the align and distribute options.
- **Align rows / Align columns / Distribute H / Distribute V** are one-click button rows. **Sheet position** is a
  3 × 3 picker. **Fill strategy** is a dropdown with a one-line description of each strategy.
- Counts under the preview (fit, overflow, to remove) and a Fits / Overflow / Remove tag on each view, updated live.
- The usable area in the preview follows the margin boxes without a Refresh.

#### Changed
- Settings sit in three tabs (Layout, Spacing, Advanced) in place of eight collapsible sections.
- The activity log is one line at the bottom. It opens by itself on a warning or error.
- The window is smaller (opens at 1180 × 780, was at least 1180 × 920).

#### Removed
- The Force-Fit and Auto-Create Overflow Sheet options, which were never implemented. Views that do not fit are
  placed below the sheet, as before.
- The five metric cards. The counts are under the preview and on the status line.

#### Fixed
- Closing the window no longer shows "Invalid call to Revit API! Revit is currently not within an API context".

User note: the layout engine and `settings.json` are the same as V029, so saved settings carry over.

### Sheet Auto Rearrange 29.0.1 (V029) and 28.2.1 (V028)

#### Fixed
- Closing the window no longer shows "Invalid call to Revit API! Revit is currently not within an API context".

### Sheet Auto Rearrange V027

#### Removed
- **Rearrange V027** is removed from the Rearrange dropdown and from the plugin. The dropdown keeps V030, V029, V028.

User note: use Rearrange V028 or later. The settings file is shared, so nothing has to be set up again.

## [7.0.0] — 2026-11-12

### View Auto Renamer 7.5.0 (V007)

#### Added
- **Load by type:** a new **Load by type** button next to **Load all views** opens a list of the nine view types
  (Sections & Callouts, Floor Plans, … Schedules). Tick the ones you want and click **Load ticked types**; only those
  views are read from the project. Types already loaded show "loaded". Loading only sections, plans, drafting views or
  schedules skips the other views entirely; Legends have no class of their own in Revit, so loading them reads all views.
- The log shows how long each load took, for example `Loaded 1,204 more views (Sections & Callouts) in 0.4 s`.

#### Changed
- **The window opens first.** It appears at once and the current sheet's views fill in right after, instead of the
  window waiting for them.
- **Grouped list:** the views are listed under a header per view type (with a count), in the same order as the filter
  popover. A new **Group by type** checkbox in the filter bar turns the grouping off; the choice is saved.
- **Groups fold:** click a group header to fold or unfold it; **Expand all** and **Collapse all** are in the selection
  toolbar. The checkbox in a group header ticks every view listed in that group, or unticks them when all were ticked
  (it shows a dash when only some are ticked).
- **List fills the window:** the view list takes all the height the window has left (at least 320 px; it was a fixed
  share of the window), and grows when the window is enlarged or when the rename panel or the log is folded.
- **Rename panel folds:** click **RENAME OPTIONS** to fold the Prefix / Find / Options / Standardize panel to one bar
  that lists the options in use. Unfolded by default; the choice is saved.
- **Log minimised:** the log opens as one bar that shows the latest line and the line count. Click **Log** to expand it
  (the Copy buttons appear then); it starts minimised on every open.
- **Faster loading.** Sheet number and detail number are read once from the viewports instead of two parameter reads on
  every view; each view's type is read once; the current sheet is found by a sheet-number filter inside Revit; schedules
  on the current sheet are found without a sheet-scoped search. **Load all views** adds all rows in one step and
  rebuilds the grid once.
- **Faster selection.** The header check box, **Select all**, **Select none** and **Invert** update the counts and
  previews once instead of once per row.

#### Fixed
- **Reset all names** (footer) now resets every row's edit name. It reset only the ticked rows, the same as
  "Reset selected names".

### View Rename panel

#### Changed
- **Bubble Renumber**, **Section Renamer** and **Auto Renamer** are now plain buttons (one version each) instead of
  dropdowns. Their tools are unchanged: Bubble Auto Renumber 9.3.0 (V009) and Section Auto Renamer 26.2.0 (V026).

#### Removed
- **View Auto Renamer V005 and V006**, **Section Auto Renamer V025**, **Bubble Auto Renumber V007 and V008**: ribbon
  buttons, code, and the catalog entries of View Auto Renamer V006 and Bubble Auto Renumber V008.

User note: the remaining versions do everything the removed ones did and use the same settings files, so nothing needs
to be set up again. A keyboard shortcut assigned to a removed button must be re-assigned to the remaining one. The
plugin goes to 7.0.0 because tool versions were removed. In View Auto Renamer the grid is empty for a moment after the
window opens, then shows the current sheet's views. The settings file gained `Version`, `GroupByViewType` and
`IsRenamePanelExpanded`; older files load unchanged and start grouped. Clicking a column header sorts inside each group.
"Select all" and the group checkboxes also tick rows inside folded groups. "Reset all names" now also undoes edits on
rows that are not ticked. If loading is still
slow on your project, send the time from the log.

## [6.54.0] — 2026-11-12

### Annotation Overlap Detection 6.0.0 (V006, new)

#### Added
- **By priority** resolve mode: in each overlapping pair the lower-priority annotation moves away (up when it sits
  above, down when below) and the higher-priority one stays.
- **Priority order** card (shown in By priority mode):
  - Presets: **Architectural plan (recommended)**: dimensions → room / space / area tags → door & window tags →
    other element tags → keynote tags → text notes. **Text notes stay** (presentation sheets) and
    **Tags stay** (schedule review).
  - Your own order: move any row up or down (the preset then shows *Custom*); **Reset** restores the recommended order.
  - **Never move** per type: those annotations stay whatever the order says.
  - **Same priority** rule: Distribute, move the upper one up, move the lower one down, or skip the pair.
- **Also check overlaps between different types** (off by default, as in V005): lets the order decide between,
  say, a door tag and a text note.
- The Status column names the element that moved ("Moved 412893").

#### Changed
- The type list groups annotations by these types (door & window tags, keynote tags, ...) instead of Revit class.
- V006 settings are saved to `%AppData%\Revit26_Plugin_Revised\AnnotationOverlapDetection\V006\settings.json`
  (version 2). The first time, V006 starts from the V005 file, so the last mode and gap carry over.

### Ribbon
- The Overlaps pulldown lists V006 first, then V005. V004 left the pulldown (latest two versions only); its code stays.

User note: the recommended order follows common drafting practice: keep what is tied to geometry (dimensions, then
room tags, then door and window tags) and move the most flexible notes first (keynotes, text notes). No published
standard ranks annotations in a collision, so change the order to suit your office standard. Move Up, Move Down and
Distribute work as in V005.

## [6.53.0] — 2026-11-12

### Sheet Auto Rearrange 29.0.0 (V029, new version next to V028)

#### Added
- New **Rearrange V029** entry at the top of the Rearrange dropdown (Sheet Create slide-out). V028 and V027 stay below it.
- New **Align & Distribute** section in the window:
  - **Align Rows** (Off / Top / Center / Bottom): views in the same row share one top, centre or bottom line.
  - **Align Columns** (Off / Left / Center / Right): views in the same column share one left, centre or right line.
    Both on gives a table: a column is as wide as its widest view, a row as tall as its tallest.
  - **Distribute H** and **Distribute V** (Off / Edge to edge / Equal spacing): spread the rows and columns across the
    usable area. Edge to edge puts the first and last view on the area edges. Equal spacing makes the gaps between
    views and the gaps to the edges the same. Off keeps the H / V gap and places the block by Sheet Position.
- Rows and columns are read from the result of the chosen Row Fill Strategy (Row Tolerance / Column Tolerance decide
  what counts as the same row or column). A row or column that is too long for the area wraps.
- The Live Sheet Preview shows the aligned layout. A note under the options says how many rows and columns were made,
  or why alignment was skipped. The same line goes to the Activity Log on Run.
- If the aligned layout does not fit the usable area, nothing is aligned: the normal packing is kept and a warning is
  logged. No view goes to overflow because of alignment. Views already in overflow stay below the sheet.
- Unit tests: `dotnet test Tests/SheetAutoRearrange.Tests`.

User note: V028 is unchanged. In V029 every new option is Off by default, so it lays out exactly like V028 until you
turn one on. Both versions share `%AppData%\Revit26_Plugin_Revised\SheetAutoRearrange\settings.json`; the file gains
`SchemaVersion` and `AlignDistribute`. Older files load as before. Saving from V028 or V027 drops the new options
back to Off.

## [6.52.0] — 2026-11-12

### Sheet Views Combine 1.0.0 (V001, new)

#### Added
- New **Combine Sheets** button on the Sheet Create panel (after Sections To Sheet).
- Lists the views on two sheets in one grid, grouped by sheet, then view type, and colour-coded by sheet
  (Sheet 1 blue, Sheet 2 amber). Sheet 1 defaults to the active sheet; Sheet 2 is picked from a list.
- Tick the views to combine and choose the target: Sheet 1, Sheet 2, another existing sheet, or a new sheet
  (number, name, title block). Ticked views from other sheets are taken off their sheet and placed on the target.
- **Unticked views already on the target**: keep them in place (the layout packs around them) or re-pack them too.
- Ticked **legends** are copied, not moved: the original stays, and the copy goes on the target at the exact same spot.
- Layout uses reading-order rows or max fill, with margins and gaps, and a to-scale preview. Views that do not fit go
  on extra sheets (A-101.1, A-101.2 …). Detail numbers are kept when free on the target; viewport types, rotation and
  title position are kept.
- **If a view fails**: skip it and report it (default; it stays on its old sheet), or stop and undo everything.
  Views checked out by another user are skipped with the reason. Step 5 lists what was moved, re-packed, copied or
  skipped and why; a dialog summarises it. The whole run is one Undo step ("Combine Sheet Views").
- Settings in `%AppData%\Revit26_Plugin_Revised\SheetViewsCombine\settings.json` (versioned).
- Unit tests: `dotnet test Tests/SheetViewsCombine.Tests`.

User note: new tool; nothing existing changes. Schedules on the sheets are not moved in this version (they stay where
they are, and the layout keeps clear of them).

## [6.51.0] — 2026-11-11

### Auto Slope By Point 34.1.0 (V034)

#### Changed
- Clicking **Run** closes every open option section (Drain options, Path & curves, Circle markers, Ridge lines,
  Export & parameters), so the results and log have room while the run goes. If the inputs fail validation the
  run does not start and the sections stay as they were.

User note: after a run the option sections are closed, and the window opens with them closed next time.
Open a section again by clicking its header.

## [6.50.1] — 2026-11-11

### Auto Slope By Point 34.0.1 (V034)

#### Fixed
- Excel Run Summary: the three V034 rows (**Path check spacing (mm)**, **Projection tolerance (mm)**, **Exact segment test**) are now written after the last V033 row (**Ridge lines**). In 34.0.0 they sat after **Max drainage distance (m)** and pushed every later row down, so a V034 report no longer lined up with a V033 one.

User note: reports from 34.0.1 have the same rows in the same places as V033, with the three V034 rows added at the end. Reports already exported by 34.0.0 are not changed.

## [6.50.0] — 2026-11-11

### Annotation Overlap Detection 5.0.0 (V005, new)

#### Added
- Resolve Overlaps: fix clashing annotations from the results grid.
  - **Move Up**: the upper element of each pair moves up until the pair is clear.
  - **Move Down**: the lower element moves down until the pair is clear.
  - **Distribute**: both move apart, half the distance each.
  - **Clear gap (mm)**: extra space left between the two (default 1.00).
  - **Resolve Selected** (the grid is now multi-select) and **Resolve All**.
- Status column (last column) with the result of each pair: Moved, Already clear, Skipped (pinned, in a group,
  owned by another user, changed in central) or Failed.
- After each run the view is re-scanned and checked again; a green banner sums up the run.
- Esc / Cancel with a Yes / No confirm (the shared cancel support from 6.40.0) while the scan or a resolve runs.
  A cancelled resolve moves nothing.
- Mode and gap are remembered in `%AppData%\Revit26_Plugin_Revised\AnnotationOverlapDetection\settings.json`.

#### Changed
- Runs in every 2D view, not only floor plans: floor, ceiling, structural and area plans, sections, elevations,
  detail and drafting views, legends and sheets. 3D views and schedules are not supported (V004: floor plans only).
- Boxes are measured along the view's own right / up directions, so "up" is up on screen in every view
  (in a section or elevation that is the model's height, in a rotated plan it is screen-up).
  In unrotated plans the X / Y values are the same as V004.

### Ribbon
- The Overlaps pulldown lists V005 first, then V004.

User note: V005 changes the model. All moves of one run are one transaction, so one Undo reverts the run.
Text notes and tags move as a whole (a tag's leader stays on its host); a dimension moves as a whole where
Revit allows it, otherwise only its text moves. V004 is unchanged and stays available.

## [6.49.0] — 2026-11-11

### Auto Slope By Point 34.0.0 (V034)

#### Added
- New build `AutoSlopeByPoint_V034` next to V033 (includes V033 33.1.0: Esc / Cancel with a Yes-No confirm) (V033 stays as the fallback in the dropdown). It is V033 plus two
  settings in **Path options** that control the check that a path link stays on the roof surface:
  - **Path check spacing (mm)**: distance between the on-roof checks along each link. Default 76.2 mm (the V033
    value, 4 per foot); range 10–2000 mm; every link still gets at least 10 checks.
  - **Projection tolerance (mm)**: height margin used when a point is matched to the roof top face. Default 1 mm
    (the V033 value); range 0.1–50 mm.
  - **Exact segment test** (toggle, off by default): also checks each link against the roof outline and every opening
    edge, then tests each piece between crossings, so a gap is caught whatever its width. Slower on big roofs.
- All three values are saved in `settings.v034.json`, written to the Excel report and to the run log.

#### Changed
- The By Point dropdown lists V034 first (also the button icon), then V033, V032, V030, Ridge V003, Multi Copies 30.

User note: with the defaults V034 gives the same results as V033. A smaller spacing catches narrow openings and
thin roof strips but builds the path graph more slowly; a larger one is faster but a link can cross them. Settings
are read from V033's file the first time, so nothing is lost.

## [6.48.0] — 2026-11-11

### Sheet Text Replace 1.2.0

#### Added
- **Found text** area under the preview grid. Click a row and the **whole text** of that note shows there (every line, not only the part Find matched), with its view, line count and character count. The text can be selected and copied with Ctrl+C.
- **Copy text** copies the whole current text of the picked note; **Copy new text** copies the whole text it will have after Apply; **Copy all found** copies the whole text of every note in the preview, one block per note with a blank line between them.
- **Copy full text** on the right-click menu of each preview row.

User note: copying only reads the notes; nothing in the model changes. Line breaks in a note are kept in the copied text. Every copy is written to the Activity Log.

## [6.47.0] — 2026-11-11

### Bubble Auto Renumber 9.3.0

#### Added
- **Numbering: Numbers or Letters.** A new Numbering row in the window chooses how the detail numbers are written: **Numbers** (1, 2, 3, as before) or **Letters** (A, B, C … Z, then AA, AB …). The preview's New # column shows the chosen style before anything is written.

#### Changed
- **Ribbon tooltip** of View Rename ▸ Bubble Renumber ▸ V009 now reads "Numbers detail bubbles 1, 2, 3 or A, B, C, top-left to bottom-right."
- **Starting Number** is now labelled **Start At**. It takes a whole number in Numbers, or one to three letters in Letters (for example A, C or AA; lower case is accepted). Switching style carries the value over: 3 becomes C, and C becomes 3.

User note: Numbers is the default, so the tool renumbers exactly as before unless you pick Letters. A letter already used by a view you left out of the run gets the usual "(D)" suffix, the same as a number does.

## [6.46.0] — 2026-11-11

### Void Openings 0.2.0 (new tool, in development)

#### Added
- **Void Openings** button on a new **Coordination** panel (Rafi_Pro_Docs2 tab, after Memory). The finished tool will find where MEP passes through structure, size the openings from clearance rules, place void families with Job IDs and cut the structure. It is being built in phases; the version stays below 1.0.0 until all of them are done.
- In this version the window covers **model and category selection**: a STRUCTURAL MODEL panel and an MEP MODEL panel. Each lists the active model and every Revit link (with Loaded / Not loaded status), and shows the element count of each category of the chosen model. You can change model and categories at any time; **Refresh** reads the project again.
- Stairs, landings and ramps are marked "Marker only, no cut": Revit is not expected to let a void family cut them.

User note: Analyze, Generate Void and Export are not in the window yet. Nothing in the model is changed by this version. The installer now also copies `Microsoft.Extensions.DependencyInjection.dll` and `Microsoft.Extensions.DependencyInjection.Abstractions.dll`.

## [6.45.0] — 2026-11-10

### Worksets & Elements Browser 4.5.0

#### Added
- **Open / Close Worksets…** (toolbar): opens Revit's own Worksets dialog, where you open and close worksets. Revit has no API to open or close a workset in a model that is already open, so the browser hands over to Revit's dialog. The button says why when the model is not workshared, is not the active model, or another command is running.
- **Reload** (toolbar): reads the worksets and elements from the model again, for example after opening or closing worksets. Checks are cleared.
- **open / closed badge** on each workset row; "closed" is shown in the warning colour. The Model card also counts the closed worksets.

#### Changed
- **Hide Empty Worksets** no longer hides closed worksets. A closed workset lists no elements only because Revit has not loaded it, so it stays in the tree with its "closed" badge.

User note: the browser stays open while Revit's Worksets dialog is shown; press Reload afterwards. With "Hide Empty Worksets" ticked you now also see closed worksets (with no elements under them); open worksets that are empty are hidden as before.

## [6.44.0] — 2026-11-10

### Merge Roofs 1.1.0

#### Added
- Esc or the new **Cancel run** button stops a running Check or Create roof. It asks "Cancel the process? Yes / No"; Yes undoes everything the run did (the new roof and any gap links are rolled back together), No carries on. The status line then reads "Cancelled by user. Nothing was changed." The detail lines and circles offered after a failed merge can be cancelled the same way.
- The Merge Roofs ribbon button has its own icon (two roofs joined into one).

#### Changed
- Check, Create roof and Cancel run are disabled or enabled to match whether a run is active.

User note: the union calculation and the single Revit call that creates the roof cannot be interrupted; Esc is acted on just before and after them.

## [6.43.0] — 2026-11-10

### Align Spot Elevations 1.8.0

#### Added
- **Distribute Spot Elev.** (Tagging panel, large button): opens the Align Spot Elevations window in *Distribute only*. The selected spot elevations are spaced along their column or row, evenly (first and last stay) or at a fixed gap in paper mm (top / left stays), and keep their other coordinate. Works on the text, the leader end points and the bend points.
- **Quick Distribute Vertical** and **Quick Distribute Horizontal** (Tagging panel, two small split buttons): the same without the window. Each lists three items: tags (the parts last ticked in the window), **Ends** (leader end points only) and **Bends** (leader bend points only). The main click runs the item used last, kept across restarts. All use the spacing last used in the window; if it was left on "Keep current spacing", even spacing is used. Even spacing needs at least three spots that have the part. One Undo step.

User note: nothing existing changed. The Distribute only mode was already in the window; these buttons are shortcuts to it. Settings files are unchanged.

## [6.42.0] — 2026-11-09

### Align Spot Elevations 1.7.1

#### Changed
- Tagging panel: the eight Quick Align buttons are now three small split buttons: **Quick Align Vertical** (tags, ends, bends), **Quick Align Horizontal** (tags, ends, bends) and **Quick Align to Tag** (ends, bends). The main click runs the item used last (kept across restarts); the arrow lists the others. The commands themselves are unchanged.

- The split buttons remember the last item you used, also after Revit restarts (saved in `%AppData%\Revit26_Plugin_Revised\AlignSpotElevations\quicksplit.json`; versioned, and a missing or unreadable file just starts on the first item).

User note: the quick-align buttons moved into the arrows. Until you pick an item, each split button runs its first one.

## [6.41.0] — 2026-11-09

### Merge Roofs 1.0.0 (new)

#### Added
- **Merge Roofs** (Roof Edit panel): select two or more footprint roofs and create one new footprint roof from their combined outline (outer boundary plus interior loops).
  - Checks for overlap, crossing edges, gaps and roofs that are not joined. Gaps up to a tolerance you set (default 5 mm) are closed; the optional checkbox "Place connecting lines across gaps" draws detail lines across them.
  - The new roof takes the first selected roof's type and level, and each edge keeps the slope of the roof edge it came from.
  - Arcs are kept when possible; if Revit rejects them the roof is created once more with straight segments. The window says which was used.
  - If the roof cannot be created, you are asked whether to place the outline as detail lines in the current view, and separately whether to mark the problem areas with circles. Nothing else changes.
- The plugin now ships the Clipper2 library (`Clipper2Lib.dll`) for the polygon union.

User note: the original roofs are not changed or deleted. Hide or delete them yourself once you are happy with the new roof.

## [6.40.0] — 2026-11-09

### Cancel a running tool (rollout started)

#### Added
- Shared cancel support (`ToolCancellation`): while a tool runs, Esc or a **Cancel** button in the window's status strip asks
  "Cancel the process? Yes / No". Yes stops the run; No carries on. Esc works while Revit is the foreground application
  (the tool window or the Revit main window has focus). Tools without a window get a small progress pop-up with a Cancel button.
- The shared window shell shows the Cancel button and disables the window content while a cancellable run is active, so a
  second run cannot be started by accident.
- A user cancel is not an error: no error dialog and no entry in the error log.
- View Auto Renamer 7.2.0: Esc / Cancel while "Load all views" or "Commit selected" runs.
- **Roof Tools group** (all tools in `Menu/RoofTools`, latest version of each): Esc / Cancel with a Yes / No confirm while the tool works.
  - Combined Roof Tools 3.2.0 (cancel while a roof is analysed; the tabs' own Run buttons call older tool versions and are not covered yet)
  - Roof Points & Slope 1.2.0, Roof Point Elevation Sync 5.1.0, Roof Point Comparison 3.1.0, Creaser Adv 12.1.0
  - Ridge By Openings 70.2.0, Ridge By Points 59.2.0, Tapered EPS 2D Pattern 6.2.0
  - Divide Inner Loops 12.2.0, Inner Loops And Perpendicular 7.2.0, Multiple Points 3.1.0, Outer Curve Divider 6.1.0,
    Roof Detail Line Intersect 14.2.0, Roof Shape From Link 2.1.0, Roof Edge Vertex Reducer 9.1.0
  - Auto Slope By Drain (Multi-Roof) 13.2.0, Auto Slope By Drain 7.3.0, Auto Slope By Point 33.1.0,
    Auto Slope By Point (Ridge) 3.2.0, Auto Slope By Point (Multi Copies) 30.2.0
  - Roof Type Manager 3.2.0, Island Roof Splitter 2.1.0, Roof Name Builder 2.2.0
- **Floor Tools group** (all tools in `Menu/FloorTools`, latest version of each): Esc / Cancel with a Yes / No confirm while the tool works,
  same behaviour as the Roof Tools: Floors And Roof From Linked Rooms 13.2.0, Floors And Roof From Linked Rooms (Via Plan View) 6.2.0, Floor Slope By Drain 1.1.0, Floor Slope By Point 1.1.0, Floor Slope By Point (Ridge) 1.1.0, Floor Slope By Point (Multi Copies) 1.1.0, Floor Points & Slope 1.1.0, Floor Divide Inner Loops 1.1.0, Floor Outer Curve Divider 1.1.0, Floor Detail Line Intersect 1.1.0, Floor Inner Loops And Perpendicular 1.1.0, Floor Edge Vertex Reducer 1.1.0, Floor Multiple Points (1/2–1/4) 1.1.0, Floor Shape From Link 1.1.0, Floor Crease Lines By Openings 1.1.0, Floor Crease Lines By Points 1.1.0, Floor Creaser 1.1.0, Floor Type Manager 1.1.0, Floor Name Builder 1.1.0, Floor Point Comparison 1.1.0, Floor Point Elevation Sync 1.1.0, Floor Tapered EPS 2D Pattern 1.1.0.

- **View Tools group** (all tools in `Menu/ViewTools`, latest version of each; View Auto Renamer was the pilot): Esc / Cancel with a Yes / No confirm
  while the tool works: Create Sections From Detail Lines 13.2.0, Floor Edge Around Sections 1.1.0, Floor Edge Element Sections 1.1.0, Floor View Focus 1.1.0, Isolated Section 1.1.0, Roof Edge Around Sections 7.3.0, Roof Edge Element Sections 4.2.0, Roof View Focus 4.2.0, Section View Auto Tagger 6.2.0, Auto Place Sections 324.2.0, Callout To Section View Placement 21.2.0, Reference Section Head Placer 15.2.0, Bubble Auto Renumber 9.2.0, Section Auto Renamer 26.2.0.
  Create Sections From Detail Lines, Auto Place Sections and the Roof / Floor Edge Sections tools create their sections in one group, so a cancel removes every
  section or viewport of the run.
- **Sheet Tools group** (all tools in `Menu/Sheet`, latest version of each): Esc / Cancel with a Yes / No confirm while the tool works: Automated Section Placer 3.2.0, Plan From Scope Box 6.2.0, Sections To Sheet 1.1.0, Sheet Auto Rearrange 28.2.0, Sheet Text Replace 1.1.0, Sheet View Arrange 1.3.0, Smart View To Sheet Placer 224.2.0.
- **Tagging Tools group** (all tools in `Menu/Tagging`, latest version of each): Esc / Cancel with a Yes / No confirm while the tool works: Align Spot Elevations 1.7.0, Floor Tag 1.1.0, Roof Tag 18.2.0, Tag To Text 1.4.0.
- **Detail Lines Tools group** (all tools in `Menu/DetailLines`, latest version of each): Esc / Cancel with a Yes / No confirm while the tool works: Detail Lines From Links 10.2.0, Detail Line Closed Loop 3.1.0, Detail Line Manager 2.1.0.
- **Dimensions group** (all tools in `Menu/Dimensions`, latest version of each): Esc / Cancel with a Yes / No confirm while the tool works: Auto Dim Detail Line 10.2.0.
- **Manage Tools group** (all tools in `Menu/Manage`, latest version of each): Esc / Cancel with a Yes / No confirm while the tool works: Annotation Overlap Detection 4.2.0, Bulk Rename 1.2.0, Delete Line Styles 1.3.0, Link Memory 2.1.0, Link Version Checker 7.2.0, ParaManager 5.2.0, Schedule Export / Import 7.2.0, Shared Parameter Studio 1.1.0, Tracker ID 2.1.0, Delete Workset 1.3.0, Workset Manager 14.2.0, Workset Renamer 5.2.0, Workset Renamer (From Excel) 5.2.0, Worksets & Elements Browser 4.4.0.
  Workset Creator 17.1.0 (new catalog entry for the V017 code: it has no ribbon button yet, so the ribbon still opens V016): Esc / Cancel while worksets are created or resynced; a cancel rolls the whole run back.
  Link Memory 2.1.0 cannot undo a link load or unload (Revit does not allow it inside a transaction): its confirm says so, and a cancel only stops before the next link.
- **Setup Tools group** (all tools in `Menu/Setup`, latest version of each): Esc / Cancel with a Yes / No confirm while the tool works: Batch Link DWG Family 2.3.0, DWG To Lines 7.1.0, DWG To DL(P) 14.1.0, DWG Manager 3.2.0, DWG Statistics 5.2.0, Export DWG to Folder 4.3.0.

#### Changed
- Manage ribbon: the **WS Creator** dropdown now lists Workset Creator V017 first (the button's own icon and click run V017), then V016 and V015. The "#" marker moved from V016 to V017.
- Tag To Text 1.4.0: the separate Cancel button is replaced by the shared Cancel button, which asks for confirmation (the run already undid everything).
- View Auto Renamer 7.2.0: the rename now runs in one transaction group.
- Auto Slope By Drain (Multi-Roof) 13.2.0 and Auto Slope By Point (Multi Copies) 30.2.0: a cancel now undoes the whole run.
  Before, roofs or copies that had already finished stayed applied. Auto Slope By Drain 7.3.0, Auto Slope By Point 33.1.0 and
  Auto Slope By Point (Ridge) 3.2.0 already rolled the roof back; their Cancel button is now the shared one in the status strip
  and asks for confirmation.
- Floor Slope By Drain 1.1.0 and Floor Slope By Point (Multi Copies) 1.1.0: a cancel now undoes the whole run (before, finished floors or copies stayed).
  Floors And Roof From Linked Rooms 13.2.0 and (Via Plan View) 6.2.0: a cancel now removes every element the run created (before, the ones already made were kept).
  Their separate "Cancel" / "Cancel Run" buttons are replaced by the shared Cancel button, which asks for confirmation.
- Create Sections From Detail Lines 13.2.0: a cancel now undoes the whole run (before, the sections already created stayed).
  Reference Section Head Placer 15.2.0: the disabled Cancel button is replaced by the shared one, which works.
- Roof Points & Slope 1.2.0: the separate "Cancel Run" button is replaced by the shared Cancel button; it asks for confirmation.

User note: cancelling a run undoes every model change made by that run (a cancelled rename leaves all view names as they
were). Files already exported or written stay. A single long Revit call cannot be interrupted, so the dialog can take a
moment to appear. Excel files written before a cancel are kept. View Auto Renamer, the Roof Tools and the Floor Tools have this so far;
the other tool groups follow. Ridge By Openings / Ridge By Points compute the ridge geometry on a background thread; that calculation cannot be
cancelled, only the Revit steps after it (reading the roof, adding points, drawing lines).

## [6.39.0] — 2026-11-06

### Ribbon tabs

#### Changed
- The ribbon now has four tabs instead of two: `Rafi_Pro_MOds` and `Rafi_Pro_MOds2` for model tools, `Rafi_Pro_Docs` and `Rafi_Pro_Docs2` for sheet tools.
  - `Rafi_Pro_MOds`: Roof Slope, Floor Slope, Shape Points, Floor Points, Floor Lines, Floor Edit, Roof Tools.
  - `Rafi_Pro_MOds2`: Roof Edit, Roof Plan View, Roof Compare, Roof Insulation, Detail Lines, Roof Utilities.
  - `Rafi_Pro_Docs`: View Create, Floor Views, View Place, View Rename, Sheet Create, Sheet Edit.
  - `Rafi_Pro_Docs2`: Tagging, DWG Tools, Family Tools, Manage, Worksets, Memory.

User note: no tool, button or command changed, only which tab its panel is on. Revit stores Quick Access Toolbar
entries by tab, panel and button, so a button pinned there from a moved panel must be pinned again.

## [6.38.2] — 2026-11-06

### Ribbon panels

#### Fixed
- Build error: `RibbonPanel.CustomPanelTitleBarBackground` does not exist in the Revit API (it belongs to AdWindows).

#### Removed
- The green Floor panel title bars added in 6.37.3. Floor panel title bars use the default colour again.

User note: only the title-bar colour changed. Floor button icons stay green.

## [6.38.1] — 2026-11-06

### Ribbon panels

#### Changed
- Renamed four Roof ribbon panels so they are not confused with the Floor panels: Utilities → Roof Utilities, Plan View → Roof Plan View, Compare → Roof Compare, Insulation → Roof Insulation.

User note: only the panel titles changed. Buttons, their names and their order are unchanged.

## [6.38.0] — 2026-11-06

### Export DWG to Folder 4.2.0

#### Added
- One export per source file: when the same DWG is placed in several views, only the first one found is listed and exported. The scan log says how many duplicates were left out.
- Worksharing check before delete, convert and re-link: elements checked out by another user, or changed in the central model, are skipped with the reason in the Result column. The tool first tries to check the elements out.

User note: the scan list is now shorter if the same DWG file appears in more than one view.

## [6.37.3] — 2026-11-04

### Changed

- The five Floor panel title bars (Floor Slope, Floor Points, Floor Lines, Floor Edit, Floor Views) are now green. User note: colour only; no behaviour change.

## [6.37.2] — 2026-11-04

### Changed

- Floor panels (Floor Slope, Floor Points, Floor Lines, Floor Edit) now use green ribbon icons, separate from the orange Roof tools. User note: icon colour only; no behaviour change.

## [6.37.1] — 2026-11-03

### Fixed
- 189 command and external-event handler entry points (older tool versions still on the ribbon: roof, sheet,
  view, workset, link, DWG, detail-line and others) now run through `ToolGuard`. An unexpected error in these
  tools is logged to `%AppData%\Revit26_Plugin_Revised\Logs`, shown in an error dialog, and no longer reaches
  Revit. No tool behaviour or version changes; no new UI.

## [6.37.0] — 2026-11-03

### Added
- New **Floor Views** ribbon panel on the Documents tab, right after **View Create**, each tool **v1.0.0 (V001)**:
  - **Floor Edge Around Sections** (from Roof Edge Around Sections V007): section views around every edge of the
    selected floors.
  - **Floor Edge Element Sections** (from Roof Edge Element Sections V004): section views where linked elements
    meet the selected floor edges.
  - **Floor View Focus** (from Roof View Focus V004): crops the plan view to the selected floors.
- **Floor Tapered EPS 2D Pattern v1.0.0 (V001)** (from Tapered EPS 2D Pattern V006), as **Floor EPS** on the
  **Floor Edit** panel: draws the tapered EPS insulation layout as a 2D detail pattern in a plan view. Like the roof
  tool, the floor must have a single outer loop (no openings).
- These four tools only read the floors; they create views and detail items. Each tool was ported from the
  latest roof version only.

### Changed
- **User note:** settings are saved separately from the roof tools, under
  `%AppData%\Revit26_Plugin_Revised\FloorEdgeAroundSections`, `...\FloorEdgeElementSections` and
  `...\FloorViewFocus`.
- The roof tools are unchanged.

## [6.36.0] — 2026-11-03

### Added
- New **Floor Edit** ribbon panel, right after **Floor Lines**, each tool **v1.0.0 (V001)**:
  - **Floor Type Manager** (from Roof Type Manager V003): floor types with their layers, Excel export, and new
    floor types created from an Excel template (compound structure, Variable layer, layer priorities).
  - **Floor Name Builder** (from Roof Name Builder V002): bulk-renames floor types, or writes a floor instance
    parameter, from INS / SLP / MAT codes.
  - **Floor Tag** (from Roof Tag V018): spot elevations on a floor's top face at its shape points or picked points.
  - **Floor Point Comparison** (from Roof Point Comparison V003): compares two floors' shape-point heights. It only
    reads the floors.
  - **Floor Point Elevation Sync** (from Roof Point Elevation Sync V005): matches two floors' shape points by plan
    position and sets the chosen heights.
- Floor Tag and Floor Point Elevation Sync refuse floors that are in a group, in a read-only model, borrowed by
  another user, or that do not support shape editing, and say why. Elevation Sync also asks before changing a floor
  whose type has no Variable layer.

### Changed
- **User note:** settings are saved separately from the roof tools, under
  `%AppData%\Revit26_Plugin_Revised\FloorNameBuilder` and `...\FloorPointElevationSync`. Floor Tag's log file is
  `Documents\FloorTag_V001_Log.txt`.
- The roof tools are unchanged.

## [6.35.0] — 2026-11-03

### Added
- New **Floor Lines** ribbon panel, right after **Floor Points**, each tool **v1.0.0 (V001)**:
  - **Floor Crease Lines By Openings** (from Ridge By Openings V070): pick a floor, choose openings as drains, and
    the crease (ridge) lines midway between them are drawn as shape points + split lines and/or detail lines.
  - **Floor Crease Lines By Points** (from Ridge By Points V059): the same, from drain points clicked on the floor.
  - **Floor Creaser** (from Creaser Adv V012): places detail items along a sloped floor's creases in the active
    view. It only reads the floor.
- The two crease-line tools refuse floors that are in a group, in a read-only model, borrowed by another user, or
  that do not support shape editing, and say why.

### Changed
- **User note:** the crease-line tools are named "Crease Lines" on floors; they are the same Voronoi ridge
  tools as on roofs. Their window titles and versions now come from the tool list (`ToolCatalog`), not from text
  fixed in the window.
- The roof tools are unchanged.

## [6.34.0] — 2026-11-03

### Added
- New **Floor Points** ribbon panel, right after **Shape Points**, with floor versions of every Shape Points tool,
  each **v1.0.0 (V001)**:
  - **Floor Divide Inner Loops** (from Divide Inner Loops V012)
  - **Floor Outer Curve Divider** (from Outer Curve Divider V006)
  - **Floor Detail Line Intersect** (from Roof Detail Line Intersect V014)
  - **Floor Inner Loops And Perpendicular** (from Inner Loops And Perpendicular V007)
  - **Floor Edge Vertex Reducer** (from Roof Edge Vertex Reducer V009)
  - **Floor Multiple Points (1/2–1/4)** (from Multiple Points V003)
  - **Floor Shape From Link** (from Roof Shape From Link V002): reads the floors in the linked files.
- All seven refuse floors that are in a group, in a read-only model, borrowed by another user, or that do not
  support shape editing, and say why. Floor Shape From Link, which changes point heights, also asks before
  changing a floor whose type has no Variable layer.
- `Shared/Services/FloorSketchProfile` (reads a floor's sketch loops; a floor has no `GetProfiles()`) and
  `Shared/Services/FloorPickFilter` (picks floors outside groups only).

### Changed
- **User note:** in **Floor Shape From Link**, "Subtract host floor thickness" is **off** by default. A floor's
  level + offset is its top surface, so the host top follows the linked surface directly. Tick it to set the host
  top one floor-type thickness lower. (The roof tool keeps it on, because a roof's base is its bottom.)
- **User note:** **Floor Inner Loops And Perpendicular** resets every shape point of the picked floor to 0 when it
  opens, as the roof tool does. Run it before sloping, or use Floor Divide Inner Loops, which only resets when you
  tick that option.
- The roof tools are unchanged.

## [6.33.0] — 2026-11-03

### Added
- Three more floor tools on the **Floor Slope** panel (floor versions of the remaining Roof Slope tools):
  - **Floor Slope By Point (Ridge) v1.0.0 (V001)**: the floor version of Auto Slope By Point (Ridge) V003. Pick a
    floor and its drain points. Drains are grouped, the ridge points between groups are lifted, and every point
    drains to a neighbour at the given slope or more.
  - **Floor Slope By Point (Multi Copies) v1.0.0 (V001)**: the floor version of Auto Slope By Point (Multi Copies)
    30. Pick a floor and its drain points, tick several slopes, and the floor is copied once per slope. Each copy is
    sloped and put on its own workset (`Floor_Slope_<n>%`). Needs a workshared model, as on roofs.
  - **Floor Points & Slope v1.0.0 (V001)**: the floor version of Roof Points & Slope V001. Pick one or more floors:
    shape points around openings, perpendicular, mid/quarter and gap-fill points, the ridges between the drain
    openings, then slope by drain (Floor Slope By Drain V001's engine), in one window and one Undo step.
  - All three refuse floors that are in a group, borrowed by another user, in a read-only model, or that do not
    support shape editing, and ask before sloping a floor whose type has no Variable layer.

### Changed
- **User note:** on the **Floor Slope** panel, **By Point** is now a pulldown (as on Roof Slope). It holds
  **By Point** (the tool that was the button), **Ridge** and **Multi Copies**. If you added the old By Point button
  to the Quick Access Toolbar, add it again from the pulldown.
- **User note:** settings are saved separately from the roof tools, under
  `%AppData%\Revit26_Plugin_Revised\FloorSlopeByPointRidge`, `...\FloorSlopeByPointMultiCopies` and
  `...\FloorPointsAndSlope`. Excel reports go to `Documents\FloorSlope_Reports` by default. The same `AutoSlope_*`
  parameters are written where they are bound to Floors.
- **User note:** Floor Points & Slope uses **openings** in the floor sketch as drains. Drain families (Plumbing
  Fixtures) are not listed there yet; use Floor Slope By Drain for floors drained by drain families.
- The roof tools are unchanged. Floor Points & Slope uses floor copies of Ridge By Openings V070's boundary,
  opening and ridge-creation services; V070 itself is untouched.

## [6.32.0] — 2026-11-03

### Added
- **Align Spot Elevations v1.6.0 (V001)**: line spot elevations up with a tag.
  - In **Align to detail lines** mode, the **Bend point line** and **End point line** boxes get a **Pick tag…**
    button next to **Pick line…**. Click one spot elevation in the view: the selected spots' bend points (or leader
    end points) line up with that tag's bend point (or end point), on a **Vertical (same X)** or
    **Horizontal (same Y)** line. Pick the same tag for both boxes to line up bends and ends together. The clicked
    tag does not need to be selected, and it stays where it is. It may be pinned or grouped, since it never moves.
  - Two new small buttons in the **Tagging** panel: **Quick Align Ends to Tag** and **Quick Align Bends to Tag**.
    Select the spots, click the button, click one tag. One Undo step.

### Changed
- **User note:** a line taken from a tag is endless, so the "Spots past the end of a line" choice does not apply
  to it. The direction (vertical or horizontal) of each tag line is remembered and is also what the two quick
  buttons use (default: vertical). The settings file moves to format version 4; older files still load.
- The Align Spot Elevations mode is now labelled **Align to detail lines or a tag**.

## [6.31.0] — 2026-11-02

### Added
- **Floor Slope** ribbon panel on the Modelling tab, next to **Roof Slope**, with two new tools:
  - **Floor Slope By Drain v1.0.0 (V001)**: the floor version of Auto Slope By Drain (Multi-Roof) V013. Pick one
    or more floors. Their drains are listed in one tab per floor, then each floor's shape points are sloped down to
    the ticked drains in one Undo step. Two kinds of drain are found:
    - openings in the floor sketch, as on roofs;
    - **drain families**: Plumbing Fixture instances hosted on the floor or standing on its top face (within
      300 mm). They are listed in a new **Fixture** group. Only fixtures whose family or type name looks like a
      drain (drain, gully, outlet, trap, sump) start ticked. When the run starts, a shape point is added at each
      ticked drain family.

    Excel export, circle markers, path options and parameter write-back are the same as on the roof tool.
  - **Floor Slope By Point v1.0.0 (V001)**: the floor version of Auto Slope By Point V033. Pick a floor, click the
    drain points on it, and the floor is sloped down to them, with optional ridge lines.
  - Both tools refuse floors that are in a group, borrowed by another user, in a read-only model, or that do not
    support shape editing, and say why.

### Changed
- **User note:** if a floor's type has no **Variable** layer, both floor tools ask before sloping it. Shape editing
  would tilt the whole slab, bottom included. Choose **Continue** to slope it anyway, or **Skip** (By Point:
  **Cancel**) to leave it unchanged.
- **User note:** the floor tools write the same `AutoSlope_*` shared parameters as the roof tools, but only where
  they are bound to the **Floors** category. If they are not bound, the run log says so and the slope is still
  applied. Settings are saved separately from the roof tools, under
  `%AppData%\Revit26_Plugin_Revised\FloorSlopeByDrain` and `...\FloorSlopeByPoint`. Excel reports go to
  `Documents\FloorSlope_Reports` by default.
- The roof slope tools are unchanged.

## [6.30.1] — 2026-11-02

### Fixed
- **View Auto Renamer 7.1.2 (V007)** — the window failed to open with "Add value to collection of type
  'UIElementCollection' threw an exception". A damaged comment in the window layout left stray text in the
  layout; it is repaired. The tool still opens with only the current sheet's views and loads the rest of the
  project when you click **Load all views**.

## [6.30.0] — 2026-11-02

### Added
- **Worksets & Elements Browser v4.3.0 (WSEB004)**
  - **Group by** drop-down in the toolbar: **Category › Type** (the old layout, still the default),
    **Type › Category**, **Category only** or **Type only**. Changing it re-shapes the tree instantly; check
    marks are cleared because the rows change.
  - **Select** and **Show in 3D** buttons on Category rows as well as Type rows. They act on every element under
    the row. **Select** sets the Revit selection directly, without opening a 3D view.
  - Right-click a row ▸ **Check same category / type in all worksets**, and a new **Check Filtered** button that
    checks every row matching the filter box.
  - **Save as Selection Set…** saves all checked elements as a Revit selection set (it appears under
    Manage ▸ Selection ▸ Edit/Load Selection Sets). You pick the name; if it already exists you are asked
    whether to replace its contents. A name used by a view filter is refused.

### Changed
- **User note:** the "checked" counter now counts rows instead of types. The selection set is a new model
  element, so in a workshared model it is created on your current active workset. Defaults are unchanged: with
  no changes to Group by the tree looks and behaves as before.

## [6.29.0] — 2026-11-02

### Added
- **Align Spot Elevations v1.5.0 (V001)** — new **Align to detail lines** mode, and a new **Align to Detail Line**
  button in the **Tagging** panel that opens the window in that mode.
  - Pick up to three detail lines, each optional: one for the **bend points**, one for the **leader end points**
    and one for the **text**. **Pick line…** hides the window until you click a straight detail line in the view;
    **Clear** removes it. A part with no line stays where it is (the text still follows its end point, as in Revit).
  - Each line has its own **Move** choice: **Auto** (whichever reaches the line, the shorter move when both do),
    **Vertical** (X stays) or **Horizontal** (Y stays). Under each line the window says whether each direction is
    possible and for how many spots; a direction that can never reach the line (a vertical line for a vertical
    move, a horizontal line for a horizontal move) is greyed out.
  - Bend points move first, then leader ends, then text. With a bend, Revit only lets the end slide along the
    bend-to-end segment, so Auto prefers the direction the end can really reach; ends that still stop short are
    marked * and counted.
  - **Spots past the end of a line:** **Skip them** (default) or **Treat the line as endless**.
  - New **Result** column in the preview: what happened to each part of each spot, and why a part was skipped.
  - Select exactly one straight detail line together with the spots before starting, and the window opens in this
    mode with that line set for the end points.

### Changed
- **User note:** settings files are now version 3 (new fields default to the old behaviour); version 1 and 2 files
  still load. The other modes and the quick-align buttons work as before. Picked lines are not saved.

## [6.28.0] — 2026-11-02

### Added
- **Align Spot Elevations v1.4.0 (V001)** — four new small buttons in the **Tagging** panel, in two stacks next to
  Quick Align Vertical / Horizontal:
  - **Quick Align Ends Vertical** and **Quick Align Ends Horizontal**: line the leader end points up in one column or
    row right away, without the window. The text moves with each end.
  - **Quick Align Bends Vertical** and **Quick Align Bends Horizontal**: the same for the leader bend points
    (shoulders). The end and text move with each bend.
  - They use the line position and spacing last used in the window, give one Undo step, and say when fewer than two
    selected spots have a leader (or a bend). A leader with a bend only lets its end slide along the bend-to-end
    segment; the result dialog counts ends that stop short of the line.

## [6.27.0] — 2026-11-02

### Added
- **Align Spot Elevations v1.3.0 (V001)**
  - New **Move** group with three checkboxes: **Text** (on by default), **Leader end point** and **Leader bend
    point (shoulder)**. Any mix can be ticked; each ticked part goes on its own column or row, is spaced on its own,
    or (Offset from point) gets its own Right / Up offset. All three modes work with all three parts.
  - Parts that are not ticked follow, as Revit moves them: the text moves with the leader end, and the end and
    text move with the bend point.
  - Spots without a leader (or without a bend) keep that point; the preview and result say how many.
  - With a bend, Revit only lets the leader end slide along the bend-to-end segment, so an end may stop short of
    its line. The preview marks these ends with * and the result dialog counts them; tick the bend point too to
    move them further.
  - The preview shows the leader end and bend moves in their own columns while those parts are ticked.

### Changed
- **Align Spot Elevations:** the preview's "Move X / Move Y" columns are now "Text X / Text Y".
- **User note:** old settings load as before (text only). Quick Align Vertical / Horizontal use the parts last
  ticked in the window.

## [6.26.0] — 2026-10-31

### Added
- **Align Spot Elevations v1.2.0 (V001)**
  - **Quick Align Vertical** and **Quick Align Horizontal**: two small buttons next to Align Spot Elevations in the
    **Tagging** panel. They line the selected tags up in one column or one row right away, without the window, using
    the line position, tolerance and spacing last used in the window. If "Reference spot" was last used, they use
    Average. One Undo step; the result dialog says what was done and lists any skipped tags.
  - **Overlap check:** the preview marks tags that would overlap another selected tag in red, and the warning counts
    them. Tag sizes are estimated from the spot type's text size and width factor and the length of the value, so
    the check is a guide, not exact. Quick align reports possible overlaps after it runs.
  - **Fit** button next to Fixed gap: sets a gap that clears the tags (the tallest tag plus 1 mm for a column, the
    widest tag plus 1 mm for a row).

### Changed
- **Align Spot Elevations:** rows of tags that stay are shown in grey in the preview.
- **User note:** the old "tags on top of each other" warning is replaced by the overlap check, which uses tag size
  instead of a 1 mm distance, so it also catches tags that are close but not stacked.

## [6.25.0] — 2026-10-31

### Added
- **Align Spot Elevations v1.1.0 (V001)** — the window now has three ways to arrange the selected tags:
  - **Align to a line** (as before), now with **Spacing along the line**: keep the current spacing, **Even**
    (first and last tag stay, the rest are spaced evenly) or **Fixed gap** (the top tag of a column or the left
    tag of a row stays, the rest follow at the gap).
  - **Distribute only**: spaces the tags evenly or at a fixed gap down their column or along their row,
    without lining them up.
  - **Offset from point**: places every tag the same distance right and up from its own measured point, so
    all leaders get the same length and direction.
  - A warning when tags would sit on top of each other after the move.
  - The last-used options are remembered in `%AppData%\Revit26_Plugin_Revised\AlignSpotElevations\settings.json`
    (versioned; a missing or unreadable file falls back to the defaults).

### Changed
- **Align Spot Elevations:** all distances (tolerance, gap, offset and the preview) are now in **paper mm**
  (model distance ÷ view scale), so they match the printed drawing at any view scale. The preview shows the
  move in X and Y for each tag.
- **User note:** the "Most common" tolerance default is now **1 mm on paper** (was 5 mm of model space, which
  at 1:100 was only 0.05 mm on paper, so it almost never found a shared line).

## [6.24.0] — 2026-10-31

### Added
- **Align Spot Elevations v1.0.0 (V001)** — new tool: **Align Spot Elevations** button in the **Tagging** panel.
  Lines up the tags of the selected spot elevations in the active view.
  - **Direction:** Vertical (one column, same position left-right) or Horizontal (one row, same position up-down).
  - **Align to:** Average, Most common (the position shared by the most tags, within a tolerance, default 5 mm),
    Median, Min, Max, or one chosen Reference spot. If "Most common" finds no shared position, the average is used.
  - Live preview with the current position, the new position and the distance each tag moves.
  - Works from the current selection, or asks you to select spot elevations.
  - Apply is **one Undo step**; if any tag cannot be moved nothing changes.
  - Pinned, grouped and other-user-owned tags are skipped and listed with the reason.
- **User note:** only the tag text moves. The measured point and the leader end stay where they are, so the
  elevation values do not change. Spot coordinates and spot slopes are not touched.
- Unit tests for the alignment maths: `dotnet test Tests/AlignSpotElevations.Tests`.
## [6.23.0] — 2026-10-31

### Added
- **Tag To Text 1.3.0 (V001)** — **multi-level grouping** in the tag table. Under *Group by type* there is now a
  **Group by … then … then …** row with three drop-downs. Each level can be **Type** (as before), **Tag category**,
  **Tag family & type** (e.g. "Roof Tag : Slope 2%"), **Tagged element's category** (e.g. Roofs, Rooms, Doors),
  **Status** (OK, no text, in a group, owned by another user, problem) or **Identical text**.
  - Levels nest in the order chosen; a level set to *(none)*, or repeated, is skipped. Every heading, at every
    level, has its own tick box and "n of N ticked".
  - The choice is remembered (`settings.json` version 3 adds `GroupLevel1`–`GroupLevel3`; older files load as before).
- **User note:** nothing changes until you pick a second or third level: the default is Type only, which is the
  grouping the table had before.
- Unit tests for the new settings: `dotnet test Tests/TagToText.Tests`.

## [6.22.0] — 2026-10-31

### Added
- **Sheet Text Replace v1.0.0 (V001)** — new tool: **Text Replace** button in the new **Sheet Edit** panel
  (next to Sheet Create). Finds
  and replaces text in the text notes on one sheet, in the views you tick.
  - **Sheet picker** with search (number or name). The active sheet is preselected when the tool opens on one.
  - **Views…** pop-up: the sheet's views grouped by view type, with a tick box and a select / clear button per
    type, a filter box and All / None. Shows each view's scale and number of text notes; views without text notes
    are greyed out, views owned by another user show a lock, legends that are also on other sheets show ⧉.
    Notes placed directly on the sheet are listed as **Sheet (no view)**.
  - **Find**, **Replace with**, **Prefix**, **Suffix**, with **Match case**, **Whole word**, **Regex** and
    **Trim spaces** (removes spaces at the start and end of each line and turns double spaces into one; line
    breaks are kept). An invalid regular expression is shown under Find and disables Apply. Prefix and suffix
    are added only to notes that change.
  - **Preview** with one row per matching note: only the found text is coloured (red, struck through) and the
    replacement (green). Rows can be unticked; only ticked rows are applied. Double-click a row to show the note
    in Revit.
  - **Summary** cards before Apply (views checked, notes scanned, matches, will change, excluded, will skip,
    plus an example) and after Apply (changed, skipped, failed, views affected, time), with one line per skipped
    or failed note. Any change to the inputs, options or views returns to the before-Apply cards.
  - **Refresh** re-reads the sheet after changes made in Revit.
  - Apply runs as **one Undo step**. Only the found text is replaced, so bold, italic, underline and lists in the
    rest of each note are kept. Notes owned by another user, in a group, read-only, needing Reload Latest, or
    changed in Revit since the preview are skipped and listed with the reason.
- **User note:** legend notes start unticked, because a legend can be on several sheets and a change shows on all
  of them; tick them in the preview to change them anyway.
- Unit tests for the find / replace rules: `dotnet test Tests/SheetTextReplace.Tests`.

## [6.21.4] — 2026-10-31

### Fixed
- **Tag To Text 1.2.1 (V001)** — the plugin builds again. The hidden-annotations check called
  `View.AreAnnotationCategoriesHidden` as a method; in the Revit 2026 API it is a property.
  No change in behaviour.

## [6.21.3] — 2026-10-30

### Fixed
- **Ribbon** — the Auto Slope By Point V033 button tooltip now shows the tool's real version (33.0.1) from the tool catalog.

## [6.21.2] — 2026-10-30

### Fixed
- **Auto Slope By Point 33.0.1 (V033)** — the roof's `AutoSlope_*` parameters are written to whatever data
  type the parameter has (whole number, number/length or text) instead of being skipped on a type mismatch.
  Parameters that still cannot be written are listed by name with the reason in the run log.
- **User note:** if a parameter stays empty, the log now says why (not bound to Roofs, read-only, unsupported type).

## [6.21.1] — 2026-10-29

### Changed
- **View Auto Renamer 7.1.1 (V007)** — faster with many views. The view-type filter is now a direct lookup
  instead of a search per row, filter changes (typing in the search boxes, ticking view types) are grouped
  into one refresh instead of one per keystroke or tick, checking a row no longer recomputes every preview
  at once, and **Load all views** refreshes the grid once instead of once per added view.
- **User note:** previews and the grid now update a fraction of a second after your last change.

## [6.21.0] — 2026-10-29

### Changed
- **View Auto Renamer 7.1.0 (V007)** — opens with only the current sheet's views instead of loading the whole
  project. If you start it on a view placed on a sheet, that sheet's views load.
  - New **Load all views** button (above the grid) loads the rest of the project when you want it. Your edits and
    selections are kept; Legends and Schedules then show all their sheets, and the sheet and view-type filters
    include the new views. The sheet filter switches to **All**.
  - If the active view is not on a sheet, the grid starts empty with a log hint; click **Load all views**.
- **User note:** the grid no longer shows every view straight away. Click **Load all views** to get the old
  behaviour. Legends and Schedules on other sheets show only the current sheet until you do.

## [6.20.0] — 2026-10-29

### Added
- **Tag To Text v1.2.0** — warns when the new text won't show in its view. After the notes are made, the tool
  checks the view for: the Text Notes category switched off in Visibility/Graphics, all annotation categories
  hidden, a view template doing either, a filter whose Visibility box is off and that matches the new notes,
  a hidden workset, and notes outside the crop region. Each reason is named in the run log ("Not visible: …")
  and in a message box after the run, and the log summary counts the warnings.
- **User note:** nothing is blocked or changed by this; the text is still created. Fix the cause in
  Visibility/Graphics (VV), the view template or the filters, and the text appears.

## [6.19.0] — 2026-10-29

### Added
- **Auto Slope By Point v33.0.0 (V033)** — new version of By Point, first in the **By Point** pulldown. Same as
  V032, plus optional **ridge lines**:
  - New **Ridge lines** section in the options: a tick box, **Draw ridge lines between drain groups** (off by
    default), and a **Line style** list with the project's line styles.
  - When ticked, the run joins the highest shape points between each pair of neighbouring drain groups and draws
    them as detail lines in the active plan view, in the chosen line style. Where three or more groups meet, the
    ridges meet at one point. Ridges never cross an opening, and small zig-zags are straightened.
  - A drain group is one pick plus its nearby points. Picks that share a shape point are one group. Ridge lines
    need 2 or more groups.
  - If the chosen line style is missing or Revit refuses it, **Thin Lines** is used; if that fails too, Revit's
    default line style. Each fallback is written to the log.
  - The Excel **Run Summary** sheet has a new last row, **Ridge lines** (lines placed, ridges, line style).

### Changed
- **By Point** pulldown — order is now V033, V032, V030, Ridge V003, Multi Copies 30. V033 supplies the
  pulldown's icon. V032 stays as the fallback.
- **User note:** V033 never changes elevations for ridge lines: the slope is exactly what V032 calculates. Ridge
  lines are placed in the same undo step as the slope, so Ctrl+Z removes both. Lines from an earlier run are
  kept, as circle markers are. The first time V033 opens it reads V032's settings (ridge lines off); after that
  it keeps its own file, `settings.v033.json`.

## [6.18.0] — 2026-10-28

### Added
- **Tag To Text v1.1.0** — work with the tag table by tag type (the Type column: Spot Elevation, Spot Slope,
  Roof Tags, Door Tags, Room Tags…):
  - **Group by type** (above the table): one collapsible heading per type, showing "3 of 5 ticked". Each heading
    has a tick box that ticks every tag of that type, or clears them when they are all ticked; a partly ticked
    type shows a partial tick, and clicking it ticks the rest. Groups stay in the table's order (spots first)
    when a column is sorted.
  - **Type** list with **Select Type** / **Clear Type**: tick or clear every tag of one type, grouped or not.
    The list shows only the types the Source tick boxes show, with how many tags each has.
  - Tags that can't be copied are never ticked, the same as **Select All**.

### Changed
- **Tag To Text** — in the table, element tags and room/area tags are now listed by type name, then by text
  (spots still come first). Before, all element tags were sorted by text only, so types were mixed.
- **Tag To Text** — changing the Source tick boxes, grouping or reloading the list while a text is being edited
  now ends the edit first, so it can't stop with an error.
- **User note:** the table opens **grouped by type** (also with settings saved by v1.0.x). Untick
  **Group by type** to get the flat list back; the choice is remembered. The settings file is now version 2;
  older files are read as before.

## [6.17.0] — 2026-10-28

### Added
- **Roof Edge Around Sections v7.2.0 (V007)** — choose which created sections to open. With **Open Views After
  Creation** set to **Ask Me**, a panel now opens inside the tool window after a run. It lists every section just
  created (name, roof, direction) with a checkbox, a search box, Select All / Clear, and **Open selected**. Only the
  ticked sections open. Close, Esc or a click outside the panel closes it without opening anything. Views that
  cannot be opened are listed in the log.

### Changed
- **Roof Edge Around Sections v7.2.0 (V007)** — Run turns off after a run that created sections. After a run the
  tool re-scans the roofs and finds the same edges again (with new names, because the views now exist), so a second
  click made duplicate sections. Run comes back on when you click **Refresh** or change a setting (distances, view
  template, merge, or naming). A run that created nothing can be retried straight away.
- **Roof Edge Around Sections** — the tool's Revit event handler now goes through the plugin's standard error
  handling (`ToolGuard`), so an unexpected error is shown and written to `%AppData%\Revit26_Plugin_Revised\Logs`.
- **User note:** "Ask Me" no longer asks Yes/No to open all sections; tick the ones you want in the list instead.
  "Open All" and "Don't Open" work as before. Old settings files load unchanged.

### Fixed
- **Roof Edge Around Sections v7.2.0 (V007)** and **Roof Edge Element Sections v4.1.2 (V004)** — switching to another
  open project while the tool window was open made Refresh and Run work on that other project, using roofs and edges
  from the first one, so section views could be created in the wrong project. Both tools now refuse, and the log names
  the project to switch back to. Run also refuses on a read-only project.
- **Roof Edge Element Sections** — its Revit event handler now goes through the plugin's standard error handling
  (`ToolGuard`), like Roof Edge Around Sections.
- **User note:** if the log says another project is active, switch back to the project the window was opened in and
  click **Refresh** (the planned-sections list is cleared when a refresh is refused).

## [6.16.1] — 2026-10-28

### Fixed
- **Creaser Adv v12.0.3 (V012)**, and V011 with the same fix (no version entry) — errors could crash Revit.
  V011 and V012 had lost the plugin's standard error handling (`ToolGuard`), so an error outside the run's own
  error handling went straight into Revit. That happened when Run was pressed with no project open, when Revit
  refused to start the edit, or when reporting a failed run back to the window failed too. The command and the
  run now go through `ToolGuard`; the window is always told when the run ends, so Run never stays locked.
- **Creaser Adv** — Run used whichever project was active, with the roof and detail item picked in the project
  the window was opened for. It now refuses, and says which project to switch back to. It also refuses on a
  read-only project.
- **Creaser Adv** — large roofs ran much slower than needed, which could leave Revit "Not Responding":
  - each roof face is checked once per solid, instead of up to four times for every edge it touches;
  - merging line ends in the drain-path (Dijkstra) step looks only at nearby points instead of every point;
  - the tool's log file stays open while the window is open, instead of being opened and closed for every line;
  - the log list scrolls once per batch of new lines, instead of once per line.
- **User note:** results are unchanged. An unexpected error during Run now also shows the standard error dialog
  and is written to `%AppData%\Revit26_Plugin_Revised\Logs` (it used to appear only in the tool's log).
  Pressing Run after switching to another project now shows an error in the log instead of running.

## [6.16.0] — 2026-10-28

### Added
- **Sections To Sheet v1.0.0 (V001)** — new **Sections To Sheet** button in the **Sheet Create** panel
  (documents tab, SloperPro_Rev_88-DCM). Puts sections on a new sheet in a tidy layout:
  - **Source:** every section marker shown in the active view, the selected markers (or section views selected
    in the Project Browser), or **Pick in view…**. Untick the ones you don't want; filter the list by name or sheet.
  - **Already on a sheet:** ticked sections that are on another sheet are taken off it (only the viewport is
    removed; the view, its marker and annotations stay) and moved to the new sheet. A confirm card lists every
    move first. Optionally delete old sheets left empty (off by default). Sections whose view, viewport or sheet
    is owned by another user (or changed in central) are skipped and reported.
  - **Layout:** **Grid** (columns that line up from row to row, spread to the full width — the default) or
    **Rows** (flow like text, each row justified, short last row left / centre / stretched). Rows from the top,
    centred or spread. Views in a row share a bottom line, so the titles line up. Sizes include each view's title.
  - **Order:** plan position of the markers (left to right, top to bottom, with a row tolerance), view number
    (2 before 10), scale (same-scale views together) or size. Detail numbers 1, 2, 3 … follow the order.
  - **New sheet:** title block, viewport type (all placed views get the same title style), sheet number
    (pre-filled with the next free one) and name. If the views don't fit, more sheets are added (numbered on,
    skipping numbers in use) — or the rest is skipped and reported.
  - **Live preview** of each new sheet before anything changes, with fill %, gaps and a mixed-scale warning.
    Sizes are measured on a temporary sheet in a rolled-back transaction, so the model is never touched by the
    preview. **Create Sheet & Place** re-checks the model and refuses if it changed since the preview.
  - Everything happens in one transaction group — **one Undo** reverts the whole run; any error rolls it all back.
  - **Remembers settings** in `%AppData%\Revit26_Plugin_Revised\SectionsToSheet\settings.json` (with a version field).
- **User note:** nothing changes until you press **Create Sheet & Place** (and confirm, when views come off other
  sheets). Section heads in plans then point to the new sheet.
- Unit tests for the layout, plan order, sheet numbering, planner and settings: `dotnet test Tests/SectionsToSheet.Tests`.

### Changed
- Plugin version in `Revit26_Plugin_Revised.csproj` set to 6.16.0 (it read 6.10.0, behind this changelog).
- **Sheet Create** panel: four visible tools now show as two stacks of two (Scope Box, Sheet Placer / Section
  Placer, Sections To Sheet). Rearrange and Arrange Views stay in the slide-out.

## [6.15.2] — 2026-10-28

### Fixed
- **Tag To Text v1.0.2** — leaders on text copied from spot elevations and spot coordinates didn't follow the
  spot's leader: the angle of the first segment and the shoulder were off. Each note is now moved so its leader
  starts exactly where the spot's shoulder meets the text, the bend is placed on the spot's shoulder point, and
  the arrow on the spotted point. Leaders without a bend stay straight (Revit no longer adds its own kink).
- **User note:** the text may sit slightly to one side of where it was before, so that the leader lines up with
  the original. Spot Coordinates: the second note (E) keeps a straight leader to the same point.

## [6.15.1] — 2026-10-27

### Fixed
- **Export DWG to Folder v4.1.2** — re-exported DWGs (imports, and links without a reachable source file)
  sometimes contained other Revit elements from the view. The tool used Temporary Isolate, which DWG export does
  not reliably honour. It now really hides every other element and category in the view (and the crop region),
  regenerates, exports, then rolls everything back.
- **User note:** the view returns exactly to its earlier state after each export — hidden elements, categories,
  crop region and view template are all restored. Nothing is saved in the model.

## [6.15.0] — 2026-10-27

### Changed
- **Auto Slope By Point v32.4.0** — the Run button is disabled after a successful run, so the same slope is not
  applied twice by accident. It stays enabled after a cancelled or failed run.
- **User note:** to run again, click **Re-pick** and pick the drains; this turns the Run button back on.

## [6.14.1] — 2026-10-26

### Fixed
- **Tag To Text v1.0.1** — Spot Elevations (and Spot Coordinates) showed "The tag shows no text." and could not
  be copied, because Revit returned an empty displayed value for them. The text is now built from the spot's
  own values ("Single/Upper Value" and "Lower Value"; "Top/Bottom Coordinate"), in the spot type's units, with
  its prefixes, suffixes and indicators.
- **User note:** if a tag still has no readable text, its row says "No text read · double-click Text to type
  it". Type the text and the row is ticked and copied like the others.

## [6.14.0] — 2026-10-26

### Added
- **Tag To Text v1.0.0 (V001)** — new **Tagging** panel on the **SloperPro-Documents** tab. Copies tags into
  text notes with leaders, at the same place and with the same text:
  - **Spot Elevation**, **Spot Coordinate** (two notes: N, then E below it), **Spot Slope**, **element tags**
    (roof, door, keynote, multi-category…) and **Room / Area / Space tags**.
  - **Source:** the selected tags, all tags in the active view, or **Pick Tags…**; a tick box per tag type.
  - **Table:** tick the tags to copy; double-click a text to edit it before it is written.
  - **Text Output:** text type (its arrowhead is used), prefix, suffix, keep leader/arrow, match tag rotation,
    and an optional source note ("From tag <Id> · <date>") in the note's Comments.
  - **Place Text In:** the same view, or a **new duplicate view**, **without** or **with detailing**, with a
    view name (made unique if taken) and an option to open it when done.
  - **Original Tags** (same view only): keep, hide in view, or delete. Tags in groups or owned by another
    user are kept.
  - **Progress:** bar, "n of N · %", current step, and Created / Skipped / Failed counts. **Cancel** stops
    the run and rolls back everything it did.
  - **Remembers settings:** the window reopens with the last-used options
    (`%AppData%\Revit26_Plugin_Revised\TagToText\settings.json`).
- **User note:** the copied text is static. It does not update when the model changes.
- Unit tests for the tool's text and settings rules: `dotnet test Tests/TagToText.Tests`.

### Changed
- Plugin version in `Revit26_Plugin_Revised.csproj` set to 6.14.0 (it read 6.10.0, behind this changelog).

## [6.13.0] — 2026-10-24

### Changed
- **Slide-outs on five crowded panels.** Each panel now has the arrow on its title bar; click it to open a
  second row of tools. No tool, button name, command or version list changed; only where the button sits.
  - **Shape Points**: Inner Loops, Outer Curve, Line Intersect and Loops + Perp. stay on the panel;
    **Vertex Reducer**, **Multi Points** and **Shape From Link** are in the slide-out.
  - **View Create**: From Lines, Around Edges and Edge Element stay; **Roof Focus** and **Isolated Section**
    are in the slide-out.
  - **Sheet Create**: Scope Box, Sheet Placer and Section Placer stay; **Rearrange** and **Arrange Views**
    are in the slide-out.
  - **Manage**: Overlaps, ParaManager, Shared Params, Schedule I/O and Link Check stay; **Del. Line Styles**,
    **Bulk Rename** and **Tracker ID** are in the slide-out.
  - **Worksets**: WS Browser, WS Creator and WS Renamer stay; **WS Renamer XL** and **Delete Workset** are in
    the slide-out.
- **User note:** the moved tools are one click further away. If you pinned one to the Quick Access Toolbar it
  still works. On the Manage panel, Schedule I/O and Link Check now sit before the slide-out tools.

### Added
- `RibbonLayoutHelper.AddStackedButtonsWithSlideOut`: stacks the visible tools, then adds the slide-out.

## [6.12.0] — 2026-10-23

### Added
- **Detail Line Manager v2.0.0 (V002)** — new top entry in a **Line Manager** dropdown in the **Detail Lines** panel.
  V001 stays below it, unchanged, now labelled *Line Manager (classic)*. V002 has everything V001 has, plus a
  **Rename styles** tab:
  - Lists the line styles used by the found lines, the styles ticked in the *Line styles* list, or every
    non-built-in style.
  - Rules, applied in order: **Find / Replace** (plain text or regular expression, match case), **Prefix**,
    **Suffix**, **Case** (UPPER, lower, Title) and **Trim and collapse spaces**.
  - A live preview shows the current and new name of each style, its line count and its status.
  - **Duplicate check**: a new name already used by another style, or given to two styles, is flagged (names are
    compared ignoring case, as Revit does). Choose **Skip it** (default) or **Add a number** — " (2)", " (3)" ….
    Names with `` \ : { } [ ] | ; < > ? ` ~ ``, empty names and built-in styles are refused.
  - Everything is checked again in Revit before the change (style renamed meanwhile, owned by another user,
    name taken); swaps and case-only changes work.
  - **Rename checked** / **Rename all valid** run as one transaction (one Ctrl+Z). If Revit refuses any rename,
    every rename is rolled back and the reason is shown in a red banner on the tab and in the log.
  - Settings are kept in `%AppData%\Revit26_Plugin_Revised\DetailLineManager_V002\settings.json` (format 3).
    On first use V002 starts from the options saved by V001; the V001 file is not changed.
- Unit tests for the rename rules and duplicate check: `dotnet test Tests/DetailLineManager.Tests`.

**User note:** the Detail Lines panel's *Line Manager* button is now a dropdown; V002 is on top and V001
(*Line Manager (classic)*) works as before.

## [6.11.0] — 2026-10-23

### Added
- **Link Memory v2.0.0 (V002)** — new top entry in a **Link Memory** dropdown in the **Memory** panel. V001 stays below
  it, unchanged, now labelled *Link Memory (classic)*. V002 remembers which links a set of views uses:
  - **Active view + related**: the active view, plus the sections, elevations, callouts and drafting views whose marks
    (or reference marks) show in it. For an active section, elevation, callout or drafting view it also collects the
    plans that show its mark (callouts and drafting views: any plan, section or elevation). For an active sheet it
    collects every view on the sheet and their related views. Each kind of mark can be switched off.
  - **Print set**: every sheet and view in a saved View/Sheet Set, plus the views placed on its sheets (option).
  - Lists **Revit, IFC, CAD links and imports, point clouds and images / PDFs**, each with the number of collected
    views it is **visible** in (Visibility/Graphics, hidden in view, view range and crop are respected).
  - **Save new**, **Update** (collect the same view or print set again and overwrite), **Rename** and **Delete**.
    A new memory is named after the print set, or after the active view.
  - **Reload links** loads the Revit, IFC and CAD links the memory uses and, if chosen (on by default), unloads the
    Revit and IFC links it doesn't use. Workshared local copies unload for the current user only; links checked out
    by someone else or in a closed workset are skipped and reported.
  - **Export to Excel**: one .xlsx with *Links*, *Views*, *Link × View* and *Info* sheets.
  - The sets saved in Link Memory V001 are imported once, as whole-model memories that reload exactly as in V001.
    The V001 file is not changed.
  - Memories are kept in `%AppData%\Revit26_Plugin_Revised\LinkMemory\memory_v002.json` (format 2).

**User note:** the Memory panel's *Link Memory* button is now a dropdown; V002 is on top and V001 (*Link Memory
(classic)*) works as before. Two limits come from Revit: CAD links can be loaded but not unloaded by an add-in, so
unused CAD links are marked *Can't unload*; and an unloaded link draws nothing, so its visibility can't be checked —
it shows as *Unknown* and is left as it is until it is loaded and the views are collected again.

## [6.10.1] — 2026-10-23

### Fixed
- **Link Version Checker v7.1.1 (V007)** — files that Explorer shows with a green tick showed **Not a cloud file** in
  *On this PC (DC)*. By default Windows can hide Desktop Connector's cloud-file state from programs such as Revit, and
  7.1.0 then gave up without looking at the file's own flags. Now:
  - while it reads a file, the tool asks Windows to show the cloud-file state to that one check, then switches back;
  - if Windows still gives none, the file's own flags decide: *Always keep* → **Always kept** (filled green tick),
    space freed or still downloading → **Online only**, neither → **Available locally** (green outline tick);
  - **Not a cloud file** appears only for a file Windows confirms is a plain file with no cloud flags;
  - hovering the status says how it was read (Windows cloud-file state, or the file's own flags).
  Still nothing is downloaded: only the folder entry is read.
- The status icons turn white on the selected row, so they stay visible on the selection, as the text already does.

**User note:** links that showed *Not a cloud file* now count under *Always kept* or *Available locally*, matching Explorer.

## [6.10.0] — 2026-10-23

### Changed
- **Link Version Checker v7.1.0 (V007)**
  - **Cloud links show their Desktop Connector status.** A link saved as `Autodesk Docs://<Account>/<Project>/…` is
    matched to the copy Desktop Connector keeps on this PC, under `%USERPROFILE%\DC\ACCDocs` (Desktop Connector 16+)
    or `%USERPROFILE%\ACCDocs`. Extra folders can be listed in `DesktopConnectorRoots` in `settings_v007.json`. That
    copy's Explorer state (Always kept, Available locally, Online only, Sync pending) now fills **On this PC (DC)** and
    the count tiles; in 7.0.0 every cloud link showed "Cloud model". A cloud link with no copy shows **No DC copy** and
    counts under the renamed **Missing / no DC copy** tile. Nothing is downloaded: only the folder entry is read.
  - **Latest from ACC?** shows the status and then the date and time of the latest version, e.g. *Yes · 06-10-2026 09:36*.
    The date is the Desktop Connector file's "Date modified", the same as Explorer's; hover it to see which file it came
    from. While a file is still syncing, the date can lag behind ACC.
  - **Always keep on this device** and **Open folder** also work on cloud links that have a Desktop Connector copy, and
    act on that copy.
  - The selected row's text is white, so *Latest from ACC?*, *In model* and *Source* stay readable on the selection.

### Removed
- **Link Version Checker v7.1.0** — the **ACC project** and **Local file date** grid columns. The date now sits in
  *Latest from ACC?*. The ACC project filter, the "other project" note in the detail panel and every Excel export column
  stay; the export's *Local file date* now also has a date for cloud links with a Desktop Connector copy.

**User note:** cloud links now count in the *On this PC* tiles. The plugin version goes from 6.8.0 (where `main` had it)
to 6.10.0, after the 6.9.0 in this changelog.

## [6.9.0] — 2026-10-23

### Added
- **Link Version Checker v7.0.0 (V007)**: new top entry in the **Link Check** dropdown, labelled
  *Link Version Checker (ACC + Cloud)*. V006 stays below it, unchanged. It's V006 plus:
  - **Cloud links are listed.** Links saved as `Autodesk Docs://<Account>/<Project>/…` (or `BIM 360://…`) get their own
    rows. V006 left them out and only counted them as "other links hidden". A link counts as a cloud link when Revit
    reports a cloud `ModelPath` or the saved path starts with `Autodesk Docs://` / `BIM 360://`. Cloud links that are not
    file references are read through their external resource reference.
  - **Source** column and count tiles: *Desktop Connector*, *Cloud link*, *Other path* (network share or local file, not
    in ACC). Other paths are hidden until you tick **Show other links**, which is remembered per user.
  - **ACC project** column: the project is read from the Desktop Connector folder (`ACCDocs\<Account>\<Project>\…`) or
    from the cloud path. It is flagged *other project* when it is not the open model's ACC project (compared by cloud
    project id when both have one, otherwise by name).
  - **Check cloud versions** button: asks ACC (`ExternalResourceReference.GetResourceVersionStatus()`) whether each loaded
    cloud link is current, and fills **Latest from ACC?** with *Yes*, *Newer in ACC* or *Unknown*. It only runs when
    pressed, so Refresh stays fast and works offline. Until then cloud links show *Not checked*, which has its own tile.
  - **Filters**: Source, ACC project, Folder (a folder and everything below it), In model and Latest drop-downs. Search now
    matches the full path as well as the name. **Clear filters** clears them all, and each active filter appears as a chip
    you can remove on its own. The count tiles now count what the other filters leave, so a tile's number is what clicking
    it shows.
  - Right-click menu: **Filter to this folder** and **Filter to this ACC project**.
  - Detail panel for a cloud link: account, ACC project (and whether it is the open model's), and project / model id.
  - Excel export: same columns in the same order, plus **Source**, **ACC project** and **Same ACC project** at the end
    (report format 2).
  - Settings: `%AppData%\Revit26_Plugin_Revised\LinkVersionChecker\settings_v007.json`. On the first run it takes the
    folder display setting from V006's `settings_v006.json`.
- Unit tests for V007's path parsing: `dotnet test Tests/LinkVersionChecker.Tests`.

**User note:** the **Link Check** button now opens V007. V006 is still in the dropdown, below it. In V007,
*Always keep on this device* and *Open folder* skip cloud links, which have no file or folder on this PC.

## [6.8.0] — 2026-10-22

### Added
- **Link Version Checker v6.1.0 (V006)**
  - **Folder display setting** in the filter bar: *Last N folders* (default, N = 2), *First N folders* or *Full folder*,
    with − / + for N (1–9). `02_ARC\Models\Building A\WIP` shows as `…\Building A\WIP` by default. The column header
    names the setting; hovering a folder shows it in full. The choice is remembered per user in
    `%AppData%\Revit26_Plugin_Revised\LinkVersionChecker\settings_v006.json`.
  - **Select several links** (Ctrl / Shift-click). **Open folder** opens one Explorer window per folder with the selected
    files highlighted, and asks first when that is more than 10 windows. **Always keep on this device** works on every
    selected file.
  - **Copy full path** (button and right-click menu): copies the full path of each selected link, one per line.
  - Right-click menu on the grid with all actions.

### Changed
- **Link Version Checker v6.1.0** — Reload and Unload stay one-link actions; they are disabled while several links are selected.

**User note:** the Folder column now starts shortened to the last 2 folders; choose *Full folder* for the previous view.
The Excel export still writes the full folder.

## [6.7.0] — 2026-10-22

### Added
- **Workset Memory v1.0.0** — new **WS Memory** button in the new **Memory** panel. Saves which worksets are open (and the
  active workset) as named sets per model, then reopens the model with exactly those worksets open.
  - The window lists the model's saved sets (Remember current, Overwrite, Delete) and a table showing, for each workset,
    whether it is open now, open in the set, and whether a reload opens or closes it.
  - **Reload worksets** closes the model and reopens it with the set's worksets open: Revit can't open or close
    worksets in a model that is already open. It is blocked while the model has unsaved changes. While the model
    closes, a blank placeholder project (`%AppData%\Revit26_Plugin_Revised\WorksetMemory\WorksetMemory_Placeholder.rvt`)
    is briefly active, because Revit can't close the active model; it is closed again afterwards.
  - Option (on by default): make the set's active workset current again after reopening.
  - The button also works with no model open: pick a remembered model and set, and it opens straight with those worksets.
  - Sets are kept per central model (every local copy shares them) in
    `%AppData%\Revit26_Plugin_Revised\WorksetMemory\memory.json`. Cloud (Autodesk Docs) models are supported.
- **Link Memory v1.0.0** — new **Link Memory** button in the **Memory** panel, next to WS Memory. Saves which Revit
  links are loaded as named sets per model, then loads and unloads links back to a set in one click, in the open model.
  - Same saved-set list and comparison table as Workset Memory, plus a run log.
  - Options: unload links the set had unloaded (on by default); also reload links already loaded, to pick up the
    latest file (off by default).
  - In a workshared local copy, links are unloaded for the current user only (Manage Links' "Unload for me"), and a
    link unloaded that way is restored without affecting other users. Loading or unloading for all users skips a link
    whose type another user has checked out, and names that user in the log.
  - Links in a closed workset, links whose file is missing and links no longer in the model are skipped and reported;
    the other links still load.
  - Sets are kept in `%AppData%\Revit26_Plugin_Revised\LinkMemory\memory.json`.

**User note:** a new **Memory** panel (after Worksets) holds the two new buttons as large buttons; no existing tool changed. Revit clears the Undo list when a link loads.

## [6.6.0] — 2026-10-22

### Added
- **Link Version Checker v6.0.0 (V006)** — new top entry in the **Link Check** dropdown (V004 and V003 stay below it,
  unchanged). One window for the open model that lists only the **.rvt links stored in an ACC Desktop Connector folder**
  (a path containing `\ACCDocs\`) and shows, for each:
  - **In model** — Loaded, Unloaded, Unloaded (for me), Closed workset or Not found.
  - **On this PC (Desktop Connector)** — Always kept (full green), Available locally (green outline), Online only (cloud),
    Sync pending, or Missing / other. Read from the Windows cloud-file state behind Explorer's icons; nothing is downloaded.
  - **Latest from ACC?** — Yes, Reload needed or Unknown. Compares the save stamp of the copy loaded in the model with the
    file on this PC. Online-only files are not compared, because reading them would download them.
  - Count tiles that filter the list, a name search, "Problems only", and Export to Excel.
  - Actions on the selected link: **Reload**, **Unload** (for you only in a workshared model), **Always keep on this
    device**, **Open folder**. Reload / Unload are refused, with the user's name, when another user owns the link.

**User note:** nested links, cloud-only (non-Desktop-Connector) ACC links, CAD and IFC links are not listed; the status bar
says how many other RVT links were hidden. V004 / V003 still cover those.

## [6.5.2] — 2026-10-22

### Changed
- **Section Auto Renamer v26.1.3** (and V025) — the Section Manager command and its rename handler now run through the
  plugin's standard error handling. A failure while opening the window or renaming now shows the full cause and is written
  to `%AppData%\Revit26_Plugin_Revised\Logs`, instead of a one-line "An unexpected error occurred" dialog. Running it with
  no project open now shows "Open a project before running Section Auto Renamer."

**User note:** no change to renaming; only error reporting differs.

## [6.5.1] — 2026-10-22

### Fixed
- **"An ItemsControl is inconsistent with its items source" in log lists.** Windows scrolled their log from inside the
  list-changed event, which made WPF throw when several lines arrived at once. The log now scrolls after the list has
  updated. Tools bumped: **Section Auto Renamer v26.1.2**, **Auto Slope By Point v32.3.1**,
  **Auto Slope By Drain (Multi-Roof) v13.1.3**, **Outer Curve Divider v6.0.2**, **Multiple Points v3.0.2**,
  **Creaser Adv v12.0.2**, **Combined Roof Tools v3.1.2**, **Roof Type Manager v3.1.2**, **Plan From Scope Box v6.1.2**,
  **Roof Shape From Link v2.0.1**, **Create Sections From Detail Lines v13.1.2**, **View Auto Renamer v6.1.2** (V006) and **v7.0.1** (V007).
  Older coexisting versions (e.g. Section Auto Renamer V025, View Auto Renamer V005) got the same fix without a version entry.

**User note:** no behaviour change beyond the fix.

## [6.5.0] — 2026-10-22

### Added
- **View Auto Renamer v7.0.0 (V007)** — opens much faster on large projects. It is the top entry in the **Auto Renamer**
  dropdown; V006 and V005 stay below it, unchanged.
  - Sheet placements for legends and schedules are found with two project-wide searches instead of two searches per sheet.
  - The views grid only builds the rows it shows when the window opens, instead of a row for every view in the project.
  - Errors now go through the plugin's standard error dialog and log (`%AppData%\Revit26_Plugin_Revised\Logs`).

**User note:** renaming, filters and settings work the same as V006 and share its settings file.

## [6.4.1] — 2026-10-22

### Changed
- **Detail Line Manager v1.1.1** — the **Line Manager** ribbon tooltip now describes the 1.1 features: deleting or joining
  overlapping lines, and seeing attached dimensions and tags before confirming a delete.

**User note:** tooltip text only; the button, its name and the tool's behaviour are unchanged.

## [6.4.0] — 2026-10-22

### Added
- **Detail Line Manager v1.1.0**
  - **Overlapping straight lines:** the search now also finds straight lines of the same style in the same view that lie on
    top of each other without being exact copies (flag "Overlaps", or "Covered by &lt;id&gt;" when a longer line covers one
    fully). Delete unused has a new option for them: **Delete covered lines** or **Join into one line** (the longest line is
    extended over the others, which are then deleted). "Show only duplicates / overlapping" includes them.
  - **Attached dimensions and tags are shown before deleting.** Delete checked / Delete all found first check the delete in
    Revit (rolled back, nothing changes) and the confirmation bar says what Revit would remove with the lines, e.g.
    "12 Dimensions, 3 Generic Annotations". Preview reports the same.
  - **Keep styles matching** (e.g. `A-*;S-*`): unused styles whose name matches are never deleted. A warning explains that
    Revit does not report styles used only by the Linework tool.
  - **Weight column shows the view's Visibility/Graphics weight** ("vg") for the line style (or Lines), read from the view
    template when it controls V/G. The tooltip shows style, V/G and element-override weights. View filters are not read.
  - **Group name** in the Flags column and a **Select groups** button.
  - **Borrow up front:** in workshared models each change first borrows all the elements it needs in one call and logs
    how many were borrowed and which are owned by other users (those are skipped), before anything changes.
  - **Progress and Cancel:** searches run in short steps with a progress count in the status strip and a **Cancel search**
    button; Revit stays usable during a long whole-project search. Cancelling keeps the previous results.
  - **Search when the window opens** setting (on by default).

### Changed
- **Detail Line Manager v1.1.0** — line-style usage across the project is counted only while the **Delete unused** tab is
  open (switching to it counts it), which makes searches from the Line thickness tab faster. The settings file is now
  format version 2; version 1 files load unchanged.
- Plugin `<Version>` set to 6.4.0 (the 6.3.1 bump had not reached the project file).

**User note:** existing options behave as before; the overlap option is off by default and searching on open stays on.
Before each change in a workshared model the tool now borrows the elements first, so elements owned by others are
listed and skipped before the change instead of during it.

## [6.3.1] — 2026-10-22

### Fixed
- **Detail Line Manager v1.0.1** — after a Line thickness change (assign style, change style line weight or per-view override),
  the active view is now redrawn straight away. Revit could leave it showing the old weights after a line-style weight change.
  The log also says whether Revit's **Thin Lines** mode is on: while it is, every line is drawn at weight 1 and the new
  weights do not show on screen.

**User note:** no change to what is saved in the model or to settings; only the redraw and the extra log lines are new.

## [6.3.0] — 2026-10-22

### Added
- **Detail Line Manager v1.0.0** (new tool, Detail Lines panel → **Line Manager**). A modeless window to find and
  clean up detail lines (lines, arcs, splines and ellipses; linked models and filled-region / sketch boundaries are left out):
  - **Scope:** Selected · Active view (default) · Views on sheets · Whole project.
  - **Advanced search:** text over line style, view name, element ID and comment (optional regular expression),
    line-style checklist, view type, line weight 1–16, length min/max (mm), curve type and workset.
  - **Show only:** duplicates / overlapping, shorter than a tolerance (default 5 mm), in groups, owned by other users.
  - **Results grid** (sortable): ID, line style, weight ("ovr" when a view override is set), view, view type, length (mm),
    curve, workset and flags, with live found / checked / duplicate / short / unused-style counts.
    **Select in Revit** and **Show element**.
  - **Delete unused:** unused line styles (checked against every curve in the project; built-in styles are never listed),
    duplicate / overlapping lines (keep oldest ID, newest ID or heaviest weight) and short lines. **Preview** is a dry run;
    **Delete checked** and **Delete all found** ask for confirmation in the window first.
  - **Line thickness:** assign a line style, change the line weight of the styles the lines use (project-wide, with a warning),
    or set / clear a per-view line weight override.
  - Lines in groups and elements owned by other users are skipped and logged. Each action is one Revit undo step and rolls
    back completely on any error. Filters and options are remembered in
    `%AppData%\Revit26_Plugin_Revised\DetailLineManager\settings.json` (with a `Version` field).

**User note:** new button only; existing tools and buttons are unchanged.

## [6.2.0] — 2026-10-22

### Added
- **Auto Slope By Point v32.3.0** — Circle markers → Highest point has a new option under the "Offset: X mm" text note:
  **Also add it at every roof boundary corner**. When ticked, each corner of the roof's outer boundary gets the same
  red "Offset: X mm" note with a leader, showing that corner's calculated elevation. Openings are not included,
  and no circle is drawn at the corners. A corner that already has the highest-point note is not labelled twice.
  The option is only available while the text note is ticked, and it needs a plan view like the other markers.

**User note:** the new option is off by default, so runs behave as before until you tick it. Existing settings load unchanged.

## [6.1.1] — 2026-10-22

### Changed
- **Auto Slope By Point v32.2.1** — the Circle markers section is more compact: each marker group is one row (on/off, line style, colour, radius) under a single column heading, with its note and options on the lines below.

**User note:** layout only; marker settings are unchanged.

## [6.1.0] — 2026-10-22

### Added
- **Auto Slope By Point v32.2.0** — "Longest 10 paths" now shows the elevation each path gives at 1 %, 1.5 % and 2 % slope (path length × slope, in mm).

### Changed
- **Auto Slope By Point v32.2.0** — the Longest 10 table drops VertexIndex, DrainIndex, ElevCalc_mm and ElevDiff_mm (narrower grid); "Copy rows" follows the same columns. The Excel workbook and the Skipped points table are unchanged.
- Labels: "N Drains Picked", "Drainage Distance (m)" (was "Max drainage distance (m)"), "Also use shape points nearby". The Drains, Slope (%) and drainage distance fields in "Every run" now sit on one row (label beside field), with their hints on a second row.
- The Every run fields and the four option sections are re-aligned on a fixed grid (labels in one column, controls at one height, hints below). The window is more compact: smaller default size (1000 × 640), tighter spacing, and the "Every run", options and log area is about 30 % shorter.

**User note:** display only; the slope calculation and the Excel export are unchanged.

## [6.0.1] — 2026-10-22

### Fixed
- **Roof Tag v18.1.2 and Roof Tag V017** — clicking OK or Cancel in the settings window threw
  "DialogResult can be set only after Window is created and shown as dialog" and rolled the tool back.
  The window is modeless, so the buttons now just close it.

## [6.0.0] — 2026-10-21

### Changed
- **Settings and logs now live in `%AppData%\Revit26_Plugin_Revised`** (and `Documents\Revit26_Plugin_Revised`), including `Logs`, instead of `Revit26_Plugin`.
- **Ribbon tabs renamed** to `SloperPro_Rev_88-MDL` and `SloperPro_Rev_88-DCM` (were `SloperPro-MDL_NT_88` and `SloperPro-DCM_NT_88`), so the Revised add-in sits beside the old one.
- **ToolGuard** treats the old `Revit26_Plugin` add-in as a separate plugin: it no longer reports it as a duplicate copy.

**User note:** existing settings and logs in the old `Revit26_Plugin` folder are not read. Tools start with default settings; copy the old tool folders across to keep them.

## [5.7.1] — 2026-10-21

### Changed
- **Auto Slope By Drain (Multi-Roof) v13.1.2** — the Longest 10 / Skipped results now sit below the
  Detected drains grid instead of beside it. Both are expanders: Detected drains is open and the
  results are closed by default.
  - **User note:** click the results header to open it. The drains grid now uses the full width right
    of the options column.

## [5.7.0] — 2026-10-21

### Changed
- **Roof Shape From Link v2.0.0 (V002)** — the final elevation now subtracts the host roof's thickness:
  `New Z = linked elevation − host roof type thickness − Subtract`. The point is then written as an
  offset from the host roof's base surface (base level elevation + Base Offset From Level), shown as
  **Offset from base**. New grid columns **Base Z**, **Thickness** and **Offset from base**, and a
  **Subtract host roof thickness** option (on by default). Thickness is the total of all layers of the
  roof type. Where a roof's base surface is sloped at a point, the measured base is used (a warning is
  logged) so the final elevations stay exact.
  - **User note:** results are lower than in V001 by the roof thickness. Untick **Subtract host roof
    thickness** to get the V001 result. Namespace is now `…RoofShapeFromLink.V002`; the ribbon button's
    internal name and the command class name are unchanged.

## [5.6.1] — 2026-10-21

### Fixed
- **Roof Shape From Link v1.1.1** — Compute no longer stops with "Cannot change or check the contents
  or Current position of CollectionView while Refresh is being deferred". The grid rows are now
  replaced without a deferred refresh.

## [5.6.0] — 2026-10-21

### Added
- **Isolated Section v1.0.0 (V001)** — new button **View Tools ▸ View Create ▸ Isolated Section**.
  Select model elements (or pick them from the window) and it makes **one 3D view** of them:
  - **Aligned to the largest side.** Each element's footprint is fitted with its smallest plan
    rectangle; the largest side is the biggest long side (length × height) of *any* selected element.
    The section box is turned in plan to be parallel to that side and holds every selected element.
  - **Or the side you choose:** long side A / B (back), short side C / D — each labelled with the
    compass direction it faces — or **Pick face…** to look straight at a face you click.
  - **Camera:** facing the side, level (default), or angled 3D (30° to the right, 35° above).
  - **Isolation:** temporary isolate (default — Revit resets it when the view is closed), permanent
    "hide everything else", or none (section box only).
  - **Linked elements:** **Pick in link…** picks elements inside loaded Revit links (the link
    transform is applied). Revit cannot isolate a single linked element, so the link instance is
    isolated and the section box hides the rest of it; the log says so.
  - 3D view type, view template, detail level, visual style, box margins (sides, top/bottom,
    front/back) and a view-name pattern (`{Category} {Id} {Count} {Side} {Date}`; a number is added
    when the name is taken). A plan preview in the window shows the elements, the box and the side.
  - One Undo step; anything that fails rolls the whole view back. Options are saved in
    `%AppData%\Revit26_Plugin\IsolatedSection\settings.json` (with a schema version).
- Unit tests for the tool's geometry (`dotnet test Tests/IsolatedSection.Tests`).

**User note:** temporary isolation lasts until the view is closed. Choose "Hide everything else
(permanent)" for a view you will put on a sheet.

## [5.5.0] — 2026-10-21

### Added — Shared Parameter Studio V001 (1.0.1)
A new **Shared Params** button on the Manage tab opens one window with four tabs. Existing tools,
including ParaManager, are unchanged.

- **Create & Assign.** Define a new shared parameter (name, data type, description, group in the file)
  and bind it to the categories you tick, as an instance or type parameter under a Properties group,
  in one step. The definition is written to the shared parameter file you choose (created if missing)
  and bound in a single undoable transaction. Names already in the file or the project are refused.
- **Merge Files.** Merge two shared parameter files into a third. GUIDs are never changed. Where both
  files define the same name or GUID differently, choose: keep the first, use the second, or keep both
  (the second is renamed). Preview first; new parameters can be added to the merged file in the same step.
- **Duplicate Check.** Finds repeated GUIDs and repeated names in a file, flags clashes with different
  data types, exports a CSV report and saves a copy without the later duplicates. The scanned file is
  never changed unless you pick it as the target (the old file is then kept as `.bak`).
- **Retrieve from Project.** Lists the shared parameters bound in the open project with GUID, type,
  binding and categories; write the ticked ones to a shared parameter file (GUIDs kept) or export a CSV.
  Project parameters that are not shared are counted, not listed.

User note: Revit's own shared parameter file setting is restored after each run. Files the tool
overwrites keep a `.bak` copy next to them.

Also in this release: a live name check on Create & Assign (red message as you type when the name is
invalid or already used), search boxes and sortable columns on Duplicate Check and Retrieve from Project
("Tick all" ticks only the shown rows), and an "Undo with Ctrl+Z" reminder after a successful create.

## [5.4.0] — 2026-10-21

### Changed — Roof Shape From Link V001 (1.1.0)
The Shape points grid now has the advanced-grid features.

- **Sort and resize.** Click a header to sort; drag a header edge to resize; reorder columns by dragging.
  The tick, Roof and Pt columns stay in place when you scroll sideways.
- **Search and filters.** A search box, a roof filter, and Status and Source filters. **Ticked only** hides
  unticked rows.
- **Group by roof** (on by default) with collapsible roof headers and a point count.
- **Status** column: OK, Snapped, Below or No link.
- **Δ vs current** column: the change each point will make, with a bar scaled to the largest change.
- A typed-in New Z is outlined so it stands out from calculated ones.
- **Columns** menu hides any column. **Compact rows** and **Reset view** are new.
- **Bulk bar** sets Source or Subtract, or ticks and unticks, for the rows that pass the filters.
  It replaces **Tick all** / **Tick none**, which now act on the visible rows.
- A summary line under the grid shows counts and the smallest, average and largest change.
- **Shape From Link** now also has a button in the **Roof Tools** panel (same tool, as in Shape Points).

User note: the old Tick all / Tick none buttons are now Tick / Untick in the bulk bar and only affect the
rows you can see. Clear the filters first to affect every row.

## [5.3.0] — 2026-10-21

### Added — Roof Shape From Link V001 (1.0.0)
A new tool in the **Shape Points** panel (button **Shape From Link**). It sets the shape-editing points of
footprint roofs from the roofs in a linked model.

- **Entry checks.** Works in a plan view only, and needs one or more footprint roofs selected before you run
  it (extrusion roofs and other elements are ignored). If either is missing, or the project has no loaded
  link, it warns and exits.
- **Linked files.** A searchable tick list of the loaded Revit links. Tick one or more.
- **Elevations.** For every shape-editing point of each selected roof the tool finds the linked roof above it
  and reads two elevations: the Z of its top (sky-facing) surface at the same X,Y (snapped to the face edge
  if the point sits within 0.5 m outside it), and the Z of its nearest shape-editing point. An option limits
  "nearest" to corner and edge points.
- **Editable grid.** Per point: Surface Z, Nearest Z, a Source choice (Surface by default), a Subtract value
  and the New Z, all editable. A global **Take elevation from** switch sets every row, and a global
  **Subtract** number (New Z = linked Z − number) fills every row's Subtract. Typing a New Z marks the row
  Manual. Points with no linked roof above start unticked so you can type a value or leave them out.
- **Change selection** lets you pick other footprint roofs without closing the window.
- **Apply** writes the ticked rows, one undo step, one transaction per roof (a roof that fails is rolled back
  on its own). Roofs owned by another user, or without shape editing on, are skipped and listed in the log.

User note: the tool never turns shape editing on; a roof needs existing shape-editing points.

## [5.2.0] — 2026-10-20

### Added — Tracker ID V002 (2.0.0)
A second Tracker ID tool next to V001. The **Tracker ID** drop-down on the Manage tab now lists
**Tracker ID V002** first and **Tracker ID V001** below it. V001 is unchanged.

- **Two pages.** *Elements & tracking* holds everything in collapsible sections (Scope, Categories &
  types, Result, Export, Status, Health); each section header shows its current choice. *Tracker ID
  naming* is only for deciding how new IDs are built.
- **Categories and types from drop-downs.** Each opens a searchable tick list with the old filters,
  counts and coverage; tick several categories and their types at once.
- **Scope:** whole model, current selection or active view.
- **Naming page:** the segment editor, separator and fallbacks, plus new **type codes** (a short code per
  type used by the Type part; blank = Type Mark as before), **upper case** (off by default) and a
  preview of the next new IDs.
- **Select & zoom** from the result, status and health grids (double-click a row).
- **Export** as CSV or Excel, and an append-only **status template** for SharePoint.
- **Status from SharePoint:** writes `Tracker_Status`, `Tracker_Progress` and `Tracker_StatusDate`
  into Revit in one undoable step, and colours the active view or a "Tracker - Status" 3D view.
- **Health check:** duplicates, copies, missing IDs, moved elements, far from grid, status gaps,
  deleted IDs; CSV report and "Fix in Result".
- **Deletion warning:** when elements with a Tracker_ID are deleted, Revit shows a warning (Ctrl+Z
  restores them) and their IDs are logged in `%AppData%\Revit26_Plugin\TrackerId_V002\Deleted`. The
  health check lists them under **Deleted** until the element is restored or the ID is cleaned up.
- **Large models:** elements are read in batches of 1,000 with a progress bar and **Cancel**, so Revit
  stays responsive.
- **Worksharing check:** before writing, the tool says who owns the elements it can't change, e.g.
  "owned by Ahmed (12), Sara (6)". Those are skipped; the rest are written.
- **First-run guide:** three short tips the first time V002 opens, and a **What is a Tracker_ID?**
  button to show them again.
- **Naming templates:** start the naming from Standard, Simple (Level-Type-Number), By zone, By grid or
  Full, then adjust.

**User note:** V001 and V002 read and write the same `Tracker_ID` parameters, so IDs are shared and you
can use either. V002 keeps its own settings (`%AppData%\Revit26_Plugin\TrackerId_V002`); the first time
it opens it starts from your V001 settings. The three status parameters are added only on the first
status import, with fixed GUIDs: `Tracker_Status` (Text, 15cff867-a1c5-4af3-bc47-21ebcde0be7e),
`Tracker_Progress` (Number, bdfb3eab-54a5-4895-bb1a-a54befce2835), `Tracker_StatusDate` (Text,
f33f9a95-3856-4c9c-a56c-f640e5ce5134). V002's CSV keeps V001's columns in the same order and appends
`Status`, `Progress_Pct`, `Status_Date` (`Schema_Version` 2). The V001 button's label now reads
"Tracker ID V001"; its internal name is unchanged.

## [5.1.0] — 2026-10-20

### Changed
- **Roof Points & Slope v1.1.0 (V001)** — redesigned window. The options no longer sit in one long
  page:
  - **Step list on the left**: Run options and steps 1–6, each with its Run tick, a number (navy
    when the step will run, grey when it won't), a one-line summary and the points it will add
    (ridge summary for step 5, drain count for step 6). These badges replace the six header tiles.
  - **Options of the selected step on the right**, laid out as label · value · unit, with the
    step's own **Run this step** tick. The **Openings** grid sits right under them, with its
    count and the Points / Perpendicular / Drain All–None buttons.
  - **Toolbar** above: roof picker (several roofs), presets, Show planned points / Clear markers.
  - **Run options** gathers Clear existing shape points first, Min spacing, the report folder and
    both Excel reports (the Auto Slope By Drain report option moved here from step 6).
  - **Activity log** is closed by default (click its title to open it), like the other tools.
  - Built from the shared styles only (`SharedStyles.xaml` v4.0 status and action brushes,
    26 px inputs, 30 px buttons, 8 px spacing); footer buttons are all the same height.

**User note:** nothing to migrate. Every option, preset and setting is the same as in 1.0.0 and
your saved `settings.json` and `presets.json` load unchanged; only where the options are shown
changed. Click a step in the list to find its options.

## [5.0.1] — 2026-10-20

### Fixed
- **Tool windows failing with "Cannot find resource named 'BrushSurfaceWindow'"** (or another
  style key) are now explained. The cause is a second, older copy of the plugin loaded in Revit:
  WPF can then load a window's styles from that copy. When Revit finishes starting, SloperPro now
  warns if another copy is loaded and shows its file path; the tool error dialog and the error log
  list the other copies too.

**User note:** if you see the warning, close Revit, delete the `.addin` file that loads the other
copy (in `C:\ProgramData\Autodesk\Revit\Addins\2026` or `%AppData%\Autodesk\Revit\Addins\2026`)
and its DLL, keep only `rf12_Revit_2026.addin`, and restart Revit.

## [5.0.0] — 2026-10-20

### Changed
- **The plugin DLL is now `Revit26_Plugin_Revised.dll`** (was `Revit26_Plugin.dll`):
  `<AssemblyName>` in the `.csproj` is `Revit26_Plugin_Revised`, so the build writes
  `Revit26_Plugin_Revised.dll` and `Revit26_Plugin_Revised.deps.json`.
- Every `pack://application:,,,/Revit26_Plugin;component/…` URI (shared styles, window resources,
  icons) now names `Revit26_Plugin_Revised`, including the windows added in 4.1.0–4.4.0 (Island Roof
  Splitter V002, Roof Points & Slope, Tracker ID…); with the old name the tool windows would fail to
  load their resources.
- `CLAUDE.md` now allows a namespace or assembly-name change when the owner asks for it, and lists
  everything such a change has to update. It also documents the `Revit26_Plugin_Revised` root
  namespace and the add-in manifest.
- Unchanged: the project file `Revit26_Plugin.csproj`, the add-in `AddInId`, and the
  `%AppData%\Revit26_Plugin` / `Documents\Revit26_Plugin` settings and log folders.

### Added
- **Add-in manifest in the repo: `Installer/rf12_Revit_2026.addin`** — loads
  `Revit26_Plugin_Revised.App` from `Rf_Revit_2026\Revit26_Plugin_Revised.dll` next to it, with the
  same file name, `AddInId` and `VendorId` as the manifest the installer writes. For a manual
  install, copy it to `%ProgramData%\Autodesk\Revit\Addins\2026\` and the build output to the
  `Rf_Revit_2026` subfolder there. The three installer scripts copy and register the new DLL and
  `.deps.json`.

**User note (breaking):** an `.addin` file whose `<Assembly>` still points at `Revit26_Plugin.dll`
loads the old build. Reinstall with the updated installer, or replace the `.addin` with
`Installer/rf12_Revit_2026.addin` and delete the old `Revit26_Plugin.dll` from the add-in folder.

## [4.4.0] — 2026-10-20

### Added
- **Roof Points & Slope v1.0.0 (V001)** — new tool in **Roof Slope ▸ Points & Slope**. One window
  runs up to six steps on one footprint roof, in order, as a single Undo step:
  1. **Points around openings** — per opening, N points (circles / others defaults, editable per
     row) or a max spacing. Same rules as Inner Loop Divider V012.
  2. **Perpendicular points** — from each group of points on an opening to the nearest boundary
     point in up to 8 directions. Same rules as Inner Loops + Perpendicular V007.
  3. **Midpoint and quarter points** — ½ and/or ¼ + ¾ of each edge, as Multiple Points V003.
  4. **Gap fill** (new) — along each edge, evenly spaced points wherever two neighbouring points
     are further apart than the interval.
  5. **Ridge between drains** — the Ridge By Openings V070 services, unchanged: ridges midway
     between the openings ticked as drains (at least two), clipped to the roof, as shape points +
     split lines and/or detail lines in the active view (line style chosen in the window).
     Openings that are not drains end the ridges that cross them.
  6. **Slope by drain** — the Auto Slope By Drain V013 engine, unchanged, towards the same
     drains, so the ridges become the high lines (roof parameters and the optional Excel report
     included).
  Steps 3 and 4 each choose their edges: boundary and/or openings, lines and/or curves. The header
  shows how many points each step will add (and the ridge lines) before anything runs; points already there are skipped.
  Before running, the window also:
  - **Check slope reach** (step 6) — estimates how many points the slope would leave at 0 (dips):
    no on-roof path to a drain within Max edge hops, or a path longer than Max path.
  - Shows **ridge problems** — ridge points not midway between their drains, and ridge points that
    fall within the minimum spacing of another point.
  - **Min spacing between points** (default 50 mm) — steps 2–4 skip a point closer than this to
    another point; the skipped count is shown. Step 1 (counts you set per opening) is never thinned.
  - **Drain checks** — openings the ridge reader and the drain detection don't agree on are listed.
  - Warns when the roof **already has slope or extra points**, and asks before running on a roof
    that already has slope. **Clear existing shape points first** (off by default) resets the roof's
    shape before step 1, inside the same Undo.
  - **Cancel Run** — stops the run between steps or during the slope; everything is rolled back.
  - **Show in Revit** — "Show planned points in Revit" puts coloured temporary markers (one colour
    per step) in the active view; each opening row has a **Show** button that highlights the opening
    and zooms to it. Markers are Revit in-canvas graphics: not saved, not on the Undo list, cleared
    on Run or Close (or with **Clear markers**).
  - **Presets** — save the current options under a name, apply or delete them later
    (`%AppData%\Revit26_Plugin\RoofPointsAndSlope\presets.json`, with a schema version).
  - **Several roofs** — select or pick several footprint roofs. A **Roof** list switches between
    them; each roof keeps its own opening ticks and counts, the step options are shared. **Run on
    All Roofs** runs them in order as one Undo step; if one fails, all are rolled back. A roof that
    can't be processed (in a group, owned by another user, no closed sketch) is skipped with the
    reason in the log.
  - **Run report** (off by default) — after a successful run, a `.xlsx` in the report folder with a
    Summary sheet and a Points sheet (Roof, Step, X (m), Y (m), Height (mm)) listing every shape
    point and the step that added it.
  If any step fails, the whole run is rolled back. Settings are saved to
  `%AppData%\Revit26_Plugin\RoofPointsAndSlope\settings.json` (with a schema version).
  Internal names: `Btn_RoofPointsAndSlope_V001`, `Pulldown_RoofPointsAndSlope`.

Unit tests for the plan geometry, the point planner and the reach estimate are in
`Tests/RoofPointsAndSlope.Tests` (`dotnet test Tests/RoofPointsAndSlope.Tests`).

**User note:** nothing changes for existing tools. Combined Roof Tools V003 and the separate
point and slope tools are unchanged and stay on the ribbon. Footprint roofs only (the openings
are read from the roof's sketch). Not yet tested in Revit: try it on a copy of a model first.

### Fixed
- **Ridge By Openings v70.1.1 (V070)** — added shape points no longer distort the roof or the slope
  worked out from them (also used by step 5 of Roof Points & Slope):
  - Each ridge point is placed on the roof's current surface. It was placed at the most common
    height of the existing points, which dented or lifted a roof that was already sloped.
  - A point Revit rejects is nudged at most 60 mm. It was moved up to half way to the roof centre
    (metres off the ridge), or snapped to the nearest edge.
  - Split lines now run along each ridge, through its points. They were drawn between each point's
    nearest left and right vertices, creasing the roof where there is no ridge.
  - A ridge point that already exists is reused instead of being added again next to it; skipped
    and rejected points are now reported in the log.

**User note:** ridges made with V070 before this fix may have dents, displaced ridge points or stray
creases; reset the shape points and run the tool again.

## [4.3.0] — 2026-10-20

### Added
- **Tracker ID 1.0.0** (`Menu/Manage/TrackerId_V001`, button **Manage ▸ Tracker ID**). Gives every
  placed element of a chosen category and types one permanent `Tracker_ID`, for progress and
  material tracking in Power BI. Four steps:
  1. **Category** — every model category with its types, elements and Tracker_ID coverage; search,
     discipline chips (Architecture / Structure / MEP) and column filters.
  2. **Types** — the category's placed types with their existing-ID status; tick the ones to process.
  3. **Tracker ID** — existing IDs are read and never changed. Missing IDs are built from eight
     segments the user can switch off and reorder: Model (code of the Revit file, from Project
     Information ▸ *Model Code*, else the discipline code in the file name such as ARC, STR or MEP),
     Zone (Zone parameter, else the scope box around the element), Level, Type, Grid (nearest grid
     crossing to the element's centre point) and three custom segments (fixed text, a parameter value
     or a running number). Default format: `NT02-ARC-ZA-L01-D09-C04-0001`. New IDs are unique across
     the whole model, compared without regard to case, and the Model segment keeps them unique across
     models. Copy-pasted elements, which carry another
     element's ID, are found and get a new ID; moved elements keep theirs. Written in one
     transaction, so one Undo reverts it.
  4. **Export** — a CSV with fixed columns (`Tracker_ID, Category, Family, Type, Type_Mark, Zone,
     Level, Grid, Count, Length_m, Area_m2, Volume_m3, Revit_ElementId, Revit_UniqueId, Model,
     Export_Date, Schema_Version, Model_Code`) for Power BI, with an optional dated copy.
- **Shared parameters** (created only if missing, Text, instance, group *Identity Data*, allowed to
  vary between group instances): `Tracker_ID` (7afba1b3-3c36-40c4-b622-104fa374d700),
  `Tracker_Zone` (00d22852-1eff-4137-aadb-5f6b94757db4), `Tracker_Level`
  (eaa79360-4694-4488-8594-17d487241e99), `Tracker_Grid` (4a010dbe-ac6c-4971-8955-22b12e4a0bea),
  `Tracker_SourceGuid` (b306dc6d-1058-4ca6-ae0a-5b3e67ed40aa). An existing parameter of the same
  name is reused and only gets the category added to its binding.

**User note:** give each Revit model its own short code in Project Information ▸ *Model Code*
(ARC, STR, MEP…) if its file name has no discipline code; the tool warns when it has to guess one.
The ID format and export path are remembered in
`%AppData%\Revit26_Plugin\TrackerId\settings.json`. Never edit `Tracker_ID` by hand: Power BI
history is keyed on it. Keep material and progress status in your Excel table on SharePoint, keyed
by `Tracker_ID`, and relate it to the exported CSV in Power BI.

## [4.2.1] — 2026-10-19

### Changed
- **Panel order** — panels now follow the workflow. SloperPro-MDL: Roof Slope, Shape Points,
  Roof Tools, Roof Edit, Plan View, Compare, Insulation, Detail Lines, **Utilities** (moved from
  first to last). SloperPro-DCM: View Create, View Place, View Rename, **Sheet Create**,
  **DWG Tools**, **Family Tools**, Manage, Worksets. No button was renamed; only panel positions
  changed.
- **Link Check** — moved from its own one-button **Links** panel into the **Manage** panel (the
  Links panel is gone). Same dropdown, same internal name `Pulldown_LinkVersionChecker`.

### Fixed
- **Buttons that could only raise an error** — removed from the ribbon because their command
  source is not in the repository:
  - Roof Slope ▸ By Point: V031, V029, Ridge V002, Multi Copies 29 (V032, V030, Ridge V003 and
    Multi Copies 30 remain).
  - DWG Tools ▸ Export DWG: V001 (V004 and V003 remain).
  - Manage ▸ Overlaps V003, ParaManager V004.
  - Worksets ▸ WS Renamer V004, WS Renamer XL FX04.

**User note:** Utilities is now at the right-hand end of SloperPro-MDL_NT_02, and Link Check is in
the Manage panel. The removed entries never worked in this build, so no working tool was lost.

## [4.2.0] — 2026-10-19

### Added
- **Plan View panel** on the SloperPro-Modelling tab, with a direct **Island Splitter** button that
  runs Island Roof Splitter V002 (2.0.0). It is the same command as the V002 entry in **Roof Edit ›
  Island Splitter**, which is unchanged.

## [4.1.0] — 2026-10-19

### Added
- **Island Roof Splitter V002 (2.0.0) on the ribbon.** Moved out of `Menu/RoofTools/WIP` to
  `Menu/RoofTools/IslandRoofSplitter_V002`, so it is now built and shipped, under the
  `Revit26_Plugin_Revised.IslandRoofSplitter.V002` namespace. It sits at the top of the **Roof Edit ›
  Island Splitter** pulldown, with V001 (WIP) below it. New in V002: an OUTPUT choice (roof only /
  roof, floor if it fails / floor only), a floor type picker, and an Element column in the islands
  grid showing what each island became. Its window title and version badge read
  `ToolCatalog.IslandRoofSplitterV002`.

**User note:** the Island Splitter pulldown button now opens V002; V001 stays in the dropdown and is
unchanged. Test V002 on a copy of your model first.

## [4.0.0] — 2026-10-19

### Changed
- **Root namespace renamed `Revit26_Plugin` → `Revit26_Plugin_Revised`** across all C# and XAML
  (`namespace`/`using` declarations, `x:Class`, `clr-namespace:`, and the command class names the
  ribbon passes to `PushButtonData`). The add-in entry class is now `Revit26_Plugin_Revised.App`,
  and the installer scripts write that `FullClassName` into the `.addin` manifest.
- **Project `<RootNamespace>` set to `Revit26_Plugin_Revised`**, so new files get the new namespace
  and embedded-resource names move with it: icon paths passed to `ImageUtils.Load` now start with
  `Revit26_Plugin_Revised.Resources.…`, and `Properties.Resources` loads
  `Revit26_Plugin_Revised.Properties.Resources`.
- Unchanged on purpose: the assembly name (`Revit26_Plugin.dll`), `pack://…/Revit26_Plugin;component`
  URIs, and the `%AppData%\Revit26_Plugin` / `Documents\Revit26_Plugin` settings and log folders, so
  existing settings and logs still load. No tool versions changed.

### Fixed
- **Ribbon icons are embedded again** — the `.csproj` clean-up in an earlier release dropped every
  `<EmbeddedResource>` line for `Resources/Icons/*.png`, so `ImageUtils.Load` could not find the
  ribbon icons. All PNGs under `Resources/Icons/` are now embedded through one wildcard; a new icon
  only needs to be dropped in its category folder.

**User note (breaking):** reinstall with the updated installer, or edit an existing `.addin` file so
`FullClassName` reads `Revit26_Plugin_Revised.App`; a manifest still pointing at
`Revit26_Plugin.App` will fail to load. Keyboard shortcuts and Quick Access Toolbar entries are keyed
to command class names and must be re-assigned.

## [3.10.2] — 2026-10-19

### Fixed
- **Ribbon tooltips read `ToolCatalog`** — every ribbon button whose tool is in `ToolCatalog` (64
  buttons) now shows the catalog title line, "Name — vX.Y.Z (build Vnnn)", instead of a build tag
  typed into the ribbon code ("Tool — V032"), which had drifted from the real versions. The
  description lines under the title are unchanged, and each dropdown's version-list tooltip follows
  automatically. Older versions without a catalog entry keep their existing tooltip. Done once in
  `RibbonLayoutHelper` (new `ToolCatalog.Find(string)` lookup by command class); no button names,
  labels or icons changed.

## [3.10.1] — 2026-10-19

### Fixed
- **Window titles and version badges come from `ToolCatalog`** — 56 tools showed a build tag
  typed into the window (caption "Tool — V012", header badge "V012"), which drifted from the real
  version. The caption is now `ToolCatalog`'s "Name — vX.Y.Z" and the header badge "vX.Y.Z", bound
  in XAML through `x:Static` (no view-model changes). Sub-dialogs (Import Preview, Show in 3D View,
  Review exported CAD) keep their own caption and show the tool's catalog version. Each tool gets a
  PATCH bump:
  Auto Place Sections v324.1.1 (V324), Annotation Overlap Detection v4.1.1 (V004), Auto Slope By Point v30.0.1 (V030), Auto Slope By Point (Multi Copies) v30.1.1 (MultiCopies30), Auto Slope By Point (Ridge) v3.1.1 (V003), Automated Section Placer v3.1.1 (V003), Bubble Auto Renumber v8.0.1 (V008), Bubble Auto Renumber v9.1.1 (V009), Bulk Rename v1.1.1 (V001), Callout To Section View Placement v21.1.1 (V021), Combined Roof Tools v3.1.1 (V003), Creaser Adv v12.0.1 (V012), Create Sections From Detail Lines v13.1.1 (V013), Detail Line Closed Loop v3.0.1 (V003), Auto Dim Detail Line v10.1.1 (V010), DWG Manager v3.1.1 (V003), DWG Statistics v5.1.1 (V005), DWG To DL(P) v14.0.1 (V014), DWG To Lines v7.0.1 (V007), Export DWG to Folder v4.1.1 (V004), Floors And Roof From Linked Rooms v13.1.1 (V013), Floors And Roof From Linked Rooms (Via Plan View) v6.1.1 (V006), Divide Inner Loops v12.1.1 (V012), Inner Loops And Perpendicular v7.1.1 (V007), Island Roof Splitter v0.2.1 (V001 (WIP)), Link Version Checker v3.0.1 (V003), Detail Lines From Links v10.1.1 (VA010), Auto Slope By Drain (Multi-Roof) v12.0.1 (V012), Auto Slope By Drain (Multi-Roof) v13.1.1 (V013), Multiple Points (1/2–1/4) v3.0.1 (V003), Outer Curve Divider v6.0.1 (V006), ParaManager v5.1.1 (V005), Plan From Scope Box v6.1.1 (V006), Reference Section Head Placer v15.1.1 (V015), Roof Detail Line Intersect v14.1.1 (V014), Roof Edge Around Sections v7.1.1 (V007), Roof Edge Element Sections v4.1.1 (V004), Roof Edge Vertex Reducer v9.0.1 (V009), Roof Name Builder v2.1.1 (V002), Roof Point Comparison v3.0.1 (V003), Roof Point Elevation Sync v5.0.1 (V005), Roof Tag v18.1.1 (V018), Roof Type Manager v3.1.1 (V003), Roof View Focus v4.1.1 (V004), Schedule Export / Import v7.1.1 (V007), Section Auto Renamer v26.1.1 (V026), Section View Auto Tagger v6.1.1 (V006), Sheet Auto Rearrange v28.1.1 (V028), Sheet View Arrange v1.2.1 (V001), Smart View To Sheet Placer v224.1.1 (V224), View Auto Renamer v6.1.1 (V006), Workset Creator v16.1.1 (V016), Workset Manager v14.1.1 (V014), Workset Renamer v5.1.1 (V005), Workset Renamer (From Excel) v5.1.1 (FX05), Worksets & Elements Browser v4.2.1 (WSEB004).

> **User note:** window captions now use the catalog tool name, so a few read slightly differently
> (for example "Curve Point Divider — V006" becomes "Outer Curve Divider — v6.0.1"). Nothing else changes.

## [3.10.0] — 2026-10-19

### Fixed
- **Bulk Rename v1.1.0** — the Manage ▸ **Bulk Rename** button now works. Its code sat in
  `Menu/RoofTools/New items`, which the build excluded, so the button pointed at a class that was
  never compiled. Moved to `Menu/Manage/BulkRename_V001` (namespace unchanged) and moved onto the
  UI standard colour tokens.

### Removed
- **Roof From Detail Lines V008 / V009** — the Roof Tools ▸ **Roof From Lines** dropdown is removed.
  Its source code is not in the repository, its git history or any backup, so both buttons could
  only show an error. It comes back when the source is found. Its `ToolCatalog` entry is kept so old
  log lines still name the tool.
- 48 committed `.zip` backups (24 MB), `Revit26_Plugin.csproj.bak`, stale copies of Export DWG V003
  and Roof Name Builder V002 in `New items`, and the excluded `LinkVersionChecker_V003_UPDATED` copy.
  Git is the version history.

### Changed
- **Folder structure** (no namespace, class, ribbon-button or GUID changes; the build compiles the
  same 2,575 files, byte for byte):
  - Wrapper levels removed, e.g. `TaperedEpsPattern2D_V006/Menu/RoofTools/Modelling/TaperedEpsPattern2D_V006/`
    → `TaperedEpsPattern2D_V006/`, `AutoSlopeByPoint_V032/AutoSlopeByPoint_V032/` → `AutoSlopeByPoint_V032/`
    (43 tools).
  - Folder names fixed: `DeatailLInes` → `DetailLines`, `Setup/Familiy` → `Setup/Family`,
    `Line&Points` → `LinesAndPoints`, `Project DWG` → `DWG`, `Work set Manager` → `WorksetManager`,
    `ByPoints_0` / `ByDrains_0` / `Create_01` / `Rename_01` / `Place_01` / `Links_02` lose their
    suffixes; `(1)`, `_1`, `_updated`, `_WOrking`, `_By_POints` / `_by_openings` normalised.
  - Auto Slope By Drain (Multi-Roof) V013 moved from `ByPoints` to `ByDrains`; Link Version Checker
    V003 moved into `Manage/Links` beside V004 / V005.
  - `.csproj`: 672 entries pointing at folders that no longer exist are removed. Six of them would
    have excluded live tools once the folders were renamed. Only `Menu/RoofTools/WIP` is excluded now.
  - CLAUDE.md: folder-layout rule added.

> **User note:** after pulling, delete the `bin` and `obj` folders (or run *Clean Solution*) before
> building, because the old build output still points at the old folder paths. No tool behaves
> differently.

## [3.9.0] — 2026-10-19

### Changed
- **UI standard v4.0 (`Shared/SharedStyles.xaml`)** — one look for every tool window: navy header,
  Revit-neutral body. Affects every window that uses the shared styles.
  - Window background is a soft grey (#F3F5F7) instead of light blue.
  - Text boxes and combo boxes are white with a visible border (the light-orange fill is gone).
  - Status colours unified: one green / amber / red / blue set replaces the per-tool tile, pill,
    banner and group colours.
  - Revit dialog density: buttons 30 px (were 38), inputs 26 px (were 32), 4 px corners, metric
    numbers 18 px semibold.
  - The main **Run** button (`RunButton`) is navy instead of red. Red is now only for destructive
    actions (`DangerButton`).
  - New semantic tokens for new code: `Surface*`, `Border*`, `ActionPrimary`, `Status{Ok,Warn,Error,Info}`
    with `Soft` / `Border` variants. All v3.x keys still exist; the per-tool status keys
    (`Tile*`, `Pill*`, `Soft*`, `Group*`, `Banner*`) are deprecated aliases and will be removed in a
    later release.
- **Auto Slope By Point v32.1.0 (V032)** — pilot for the UI standard: window uses the semantic
  tokens only, and the window title shows the version from `ToolCatalog`. Given its own
  `ToolCatalog` entry (it was falling back to a hard-coded 32.0.0). No behaviour change.

- **UI standard rolled out to 49 more tools** — the newest version of each tool now uses
  the semantic tokens instead of the deprecated per-tool colour keys (MINOR bump each, no behaviour
  change). Link Version Checker V004 also stops hard-coding its colours and now loads the shared
  styles. Tools already on the standard (no deprecated keys) are unchanged: Detail Line Closed
  Loop, Outer Curve Divider, Roof Edge Vertex Reducer, Multiple Points, Creaser Adv, Roof Point
  Elevation Sync, Roof Point Comparison, Tapered EPS 2D Pattern (keeps its own group colours),
  DWG To Lines, DWG To DL(P). New `ToolCatalog` entries for the versions the ribbon actually opens:
  Auto Slope By Drain (Multi-Roof) V013 and Bubble Auto Renumber V009.
  - Detail Lines From Links v10.1.0 (VA010)
  - Auto Dim Detail Line v10.1.0 (V010)
  - Floors And Roof From Linked Rooms v13.1.0 (V013)
  - Floors And Roof From Linked Rooms (Via Plan View) v6.1.0 (V006)
  - ParaManager v5.1.0 (V005)
  - Schedule Export / Import v7.1.0 (V007)
  - Annotation Overlap Detection v4.1.0 (V004)
  - Worksets & Elements Browser v4.1.0 (WSEB004)
  - Workset Manager v14.1.0 (V014)
  - Workset Renamer v5.1.0 (V005)
  - Workset Renamer (From Excel) v5.1.0 (FX05)
  - Auto Slope By Point (Ridge) v3.1.0 (V003)
  - Auto Slope By Point (Multi Copies) v30.1.0 (MultiCopies30)
  - Auto Slope By Drain v7.1.0 (V007)
  - Auto Slope By Drain (Multi-Roof) v13.1.0 (V013)
  - Divide Inner Loops v12.1.0 (V012)
  - Roof Detail Line Intersect v14.1.0 (V014)
  - Inner Loops And Perpendicular v7.1.0 (V007)
  - Ridge By Openings v70.1.0 (V070)
  - Ridge By Points v59.1.0 (V059)
  - Roof Tag v18.1.0 (V018)
  - Combined Roof Tools v3.1.0 (V003)
  - Roof Type Manager v3.1.0 (V003)
  - Batch Link DWG Family v2.1.0 (V002)
  - DWG Manager v3.1.0 (V003)
  - DWG Statistics v5.1.0 (V005)
  - Export DWG to Folder v4.1.0 (V004)
  - Plan From Scope Box v6.1.0 (V006)
  - Smart View To Sheet Placer v224.1.0 (V224)
  - Automated Section Placer v3.1.0 (V003)
  - Sheet Auto Rearrange v28.1.0 (V028)
  - Sheet View Arrange v1.2.0 (V001)
  - Roof Edge Around Sections v7.1.0 (V007)
  - Roof Edge Element Sections v4.1.0 (V004)
  - Roof Name Builder v2.1.0 (V002)
  - Island Roof Splitter v0.2.0 (V001 (WIP))
  - Link Version Checker v4.1.0 (V004)
  - Roof View Focus v4.1.0 (V004)
  - Create Sections From Detail Lines v13.1.0 (V013)
  - Auto Place Sections v324.1.0 (V324)
  - Callout To Section View Placement v21.1.0 (V021)
  - Reference Section Head Placer v15.1.0 (V015)
  - Section View Auto Tagger v6.1.0 (V006)
  - View Auto Renamer v6.1.0 (V006)
  - Bubble Auto Renumber v9.1.0 (V009)
  - Section Auto Renamer v26.1.0 (V026)
  - Delete Workset v1.1.0 (V001)
  - Delete Line Styles v1.1.0 (V001)
  - Workset Creator v16.1.0 (V016)

- **Every current tool window now uses `ToolWindowShell`** — the last seven windows that built
  their own layout (six tools) now use the shared header / body / footer shell: one scrolling body,
  status strip with progress in the footer, primary action → Close on the right. Master-detail
  windows (Link Version Checker, Tapered EPS 2D) size their body to the window so the grid / live
  preview stays in view. No behaviour change.
  - Worksets & Elements Browser v4.2.0 (WSEB004): 3D view picker dialog moved onto ToolWindowShell.
  - Delete Line Styles v1.2.0 (V001): window moved onto ToolWindowShell; light filter toolbar replaces the dark inline-coloured one; title/version from ToolCatalog.
  - Delete Workset v1.2.0 (V001): window moved onto ToolWindowShell; light filter toolbar replaces the dark inline-coloured one; title/version from ToolCatalog.
  - Batch Link DWG Family v2.2.0 (V002): window moved onto ToolWindowShell; live log moved into the body; title/version from ToolCatalog.
  - Tapered EPS 2D Pattern v6.1.0 (V006): window moved onto ToolWindowShell and now loads SharedStyles (its style keys previously fell back to default WPF chrome); preview stays in view.
  - Link Version Checker v4.2.0 (V004): window moved onto ToolWindowShell (busy overlay kept on top); title/version from ToolCatalog.
  - Auto Slope By Drain v7.2.0 (V007): window moved onto ToolWindowShell; footer Cancel · Run → Close (new Close button); title/version from ToolCatalog.

> **User note:** tool windows look different (grey background, white inputs, smaller buttons, navy
> Run button). Nothing about what the tools do has changed. Report any window where text is clipped
> or a control is hard to see.

## [3.8.0] — 2026-10-17

### Added
- **Export DWG to Folder v4.0.0 (V004)** — added to Setup ▸ Project Tools ▸ **Export DWG** dropdown
  as the top (newest) entry, labelled `Export DWG V004 #`; V003 and V001 stay available below it.
  Adds layer-property export modes, a post-export review step and an export manifest.
  Internal button name: `Btn_ExportDwgToFolder_V004`.
- **Workset Creator v16.0.0 (V016)** — added to the new Worksets panel ▸ **WS Creator** dropdown as
  the top entry, labelled `Workset Creator V016 #`; V015 stays below it. Internal button name:
  `Btn_WorksetCreator_V016`. Also given its first `ToolCatalog` entry, so ToolGuard's error dialog
  and daily log name the tool and version.
- **Worksets ribbon panel** — new panel on the SloperPro-Documents tab, after Manage, holding every
  workset tool: WS Browser, WS Creator, WS Renamer, WS Renamer XL, Delete Workset.
- **Link Version Checker v4.0.0 (V004)** — all three scan modes added to the top of the **Link
  Check** dropdown, labelled `… V004 #`; V003's three modes stay below. V004 sees ACC / Autodesk
  Docs cloud links that V003 silently dropped, and adds a Source column with a 13-value filter.
  Internal button names: `Btn_LinkVersionChecker_InModel_V004`, `_PreOpen_V004`, `_Folder_V004`;
  Pre-Open and Folder Audit keep their always-available class so they work with no project open.
  Own `ToolCatalog` entry added.
- **Links ribbon panel** — new panel after Worksets holding the **Link Check** dropdown.
- **DWG Tools panel** — the Setup **Project Tools** panel is renamed **DWG Tools**; its four buttons
  (DWG To DL(P), Export DWG, DWG Manager, DWG Statistics) were already all DWG tools. Nothing moved,
  and the separate **Family Tools** panel still marks the two family-editor-only DWG tools
  (Batch Link DWG, DWG To Lines).

### Changed
- **Manage panel** — workset tools moved out to the new Worksets panel and **Link Check** to the new
  Links panel. Manage now holds Overlaps, ParaManager, Del. Line Styles, Bulk Rename and Schedule I/O.
- **Plugin version** — `<Version>` in the .csproj corrected from 3.6.0 (it had been left behind at
  the 3.7.0 release) to 3.8.0.
- **Ribbon naming convention** — the most recently added version of a tool carries a trailing `#`
  in its dropdown label.

### Removed
- **Workset Manager (V013, V014)** — removed from the ribbon on request. The commands, windows and
  `ToolCatalog` entry stay in the project, so the buttons can be restored by re-adding the two
  `PushButtonData` entries and the `Pulldown_WorksetManager` wiring in `ManageRibbon.cs`.

### Removed
- **File Status Checker (V001, V002)** — the tool was deleted from the repo
  (`Menu\Manage\Links`, now excluded in the .csproj), so its ribbon buttons and `ToolCatalog`
  entry were removed with it.

### Fixed
- **Duplicate Link Version Checker V003 source** — a second copy of the V003 tool
  (`Menu\Manage\Links_02\LinkVersionChecker_V003_UPDATED\lvc`, 18 files with the same
  namespaces as the live tool) had landed in a compiled path and would have failed the build with
  duplicate type definitions. Excluded in the .csproj (Compile / EmbeddedResource / None / Page);
  the folder can be deleted outright.
- **Link load-time logger registered once.** V003 and V004 share
  `%AppData%\Revit26_Plugin\LinkVersionChecker\loadtimes.json`, so only V004's logger is
  registered now — registering both would double-handle Revit's link-load events. V003 still reads
  the same file.

#### User note
Workset Manager no longer appears on the ribbon. Every other workset tool is unchanged but now lives
in the **Worksets** panel instead of **Manage**, and Link Check has moved to the new **Links**
panel, where V004 is now the top set of entries.

---

## [3.7.0] — 2026-10-15

### Added
- **Export DWG to Folder v3.0.0 (V003)** — added to the Setup ▸ Project ▸ **Export DWG** dropdown,
  above V001 (V001 stays available). Includes scan scope, delete-after-export mode, a grouped
  tick/untick grid and log export (auto-save or save-as picker).
- **Roof Name Builder v2.0.0 (V002)** — Roof ribbon, new **Roof Edit** panel. Bulk renames roof
  types/instances with configurable INS/SLP/MAT codes.
- **Island Roof Splitter v0.1.0 (V001, WIP)** — Roof ribbon, **Roof Edit** panel. Work in progress:
  try it on a copy of your model.
- **Link Version Checker v3.0.0 (V003)** — new **Link Check** dropdown in the Manage panel
  (Pre-Open, In-Model, Folder Audit). Starts a load-time logger when Revit starts.

---

## [3.6.0] — 2026-10-14

### Added
- **AutoSlopeByDrain V007** (single-roof) registered in RoofToolsRibbon — the tool existed in source
  but had no ribbon entry; added to the `Pulldown_AutoSlopeByDrain` pulldown as third item
  (order: V012 → V011 → V007), with its own icon (`by_drain_16.png`) to distinguish it from the
  multi-roof entries. Internal button name: `Btn_AutoSlopeByDrain_V007`.

### Changed
- **ToolCatalog** — synced all 44 stale tool-version entries to match the highest version registered
  in the ribbon files. No tool public behaviour changed; tooltips, window titles and error dialogs
  now show the correct current version for every tool.

---

## [3.5.0] — 2026-10-13

### Added
- **InnerLoopDivider V012** added to RoofToolsRibbon Shape Points panel as primary pulldown button (order: V012 → V011 → V010).
- **DwgManager V003** added to SetupRibbon Project panel as primary pulldown button; V002 remains as secondary.
- **DwgStatistics V005** added to SetupRibbon Project panel as new pulldown button.

### Fixed
- **DwgManager V002** button had wrong namespace () — corrected to .

### Changed
- ToolCatalog:  version corrected to 12.0.0 / V012;  to 3.0.0 / V003;  to 5.0.0 / V005;  entry added at 5.0.0 / V005.

## [3.4.0] — 2026-10-13

### Added
- **TaperedEpsPattern2D** registered in ToolCatalog (version 6.0.0 / V006) — the tool existed in
  source (V001-V006) but had no catalog entry; ribbon tooltips, window titles and error dialogs now
  read from the catalog like every other tool.

### Fixed
- **TaperedEpsPattern2D ribbon (Insulation panel)**:
  - Btn_TaperedEpsPattern2D_V002 (new): correct button for V002 (V002.Commands).
  - Btn_TaperedEpsPattern2D_V004: corrected command class from V006.Commands to V004.Commands.
  - Btn_TaperedEpsPattern2D_V005 (previously wired to V002 code): corrected to V005.Commands.
  - Btn_TaperedEpsPattern2D_V006 (new): button for V006 (V006.Commands).
  - Pulldown primary is now V006 (highest); order V006, V005, V004, V002, V001 per CLAUDE.md
    convention (highest first, descending).

## [3.3.0] — 2026-10-08

### Added
- **DWG Manager v2.0.0 (V002)** — lists every CAD link and import, grouped Linked / Imported →
  view type, one row per file per view (a file placed in three views shows three rows).
  - Metric cards (CAD files, linked, imported, instances), filter, Select All / Clear Selection,
    sortable columns (sorting stays inside the groups), collapsible groups.
  - **Open Views** opens the views of up to 5 ticked rows.
  - **IDs** shows a row's element IDs; click an ID to select it and zoom to it. IDs not drawn in the
    active view are greyed out; this updates when you come back to the window after switching views.
  - **Delete** per row (inline confirmation with its own purge tick) and **Delete Selected (n)** in
    the toolbar and footer for any number of ticked rows (asks first).
  - **Purge on delete** removes a CAD link / import type only when no instance of it is left anywhere
    in the model; otherwise the type is kept and the log says why.
  - Log with Copy All / Copy Selected / Clear, and a completion summary
    ("X deleted | Y skipped | Z failed | N type(s) purged").
  - Replaces the unreleased V001 draft, which did not build on Revit 2026 and changed the model
    from outside a Revit API context. Actions stop if the active document is not the one the window
    was opened for; elements owned by another user are skipped.

  **User note:** Delete removes only the instances in the row's view. Purge never removes a CAD type
  that is still placed in another view. Ctrl+Z in Revit undoes a delete.

### Changed
- **Export DWG to Folder v2.0.0 (V001)** — you now choose what to scan and what to export:
  - **Nothing is scanned when the window opens.** A new **Scan Scope** card has Source (Linked /
    Imported) and View type (Plan / Section / Drafting / No Views) boxes and a **Scan** button. All six
    boxes start unticked every time; Scan stays off until at least one source and one view type are
    ticked. The scan collects only DWGs inside that scope (and skips the slow "find views for
    model-space imports" pass when only Drafting is ticked).
  - **Advanced list of the scanned DWGs**, grouped Source → View type with collapsible groups and
    "Collapse All / Expand All": Name, Source, View Type, Host View, Sheet, Output File, Element ID and
    Status columns; click a header to sort inside the groups; a filter box (every word must match);
    **Select All / Select None** and a header tick box that act on the shown rows; Space ticks the
    highlighted rows; virtualised for large lists. **Every row starts unticked.**
  - **Status pre-check** while the list loads: a linked DWG whose source file can't be found, or an
    imported DWG with no host view, shows ⚠ and counts under the new **Issues** tile. During an export
    each ticked row updates live: Queued → Exporting… → Exported / Skipped / Failed.
  - **Export (n)** (was "Run") exports only the ticked rows and shows how many are ticked. It is off
    until a folder is set and at least one row is ticked.
  - **Three progress bars** in the footer — Scanning, Loading list and Exporting — each with a count
    and a percentage (grey = not started, blue = running, green = done, amber = finished with failures
    or stopped). The window repaints while Revit works, so the bars move during a long scan or export.
  - **Reset** (footer, left) unticks the scope and clears the list and the bars.
  - Header tiles are now Scanned / Linked / Imported / Ready / Issues / Selected. The window is wider
    (920 px) for the grid, and the folder picker is a standard folder dialog.
  - Settings file format version 2: the scan scope is no longer remembered. Version-1 files load; their
    scope fields are ignored. Output folder, subfolders, sidecar and overwrite are still remembered.
  - Opening the tool now goes through `ToolGuard`, and a Revit request that Revit refuses no longer
    leaves the window stuck as busy.

**User note:** v1 scanned the whole model on open and exported every DWG that passed the source and
view-type boxes. In v2 those boxes only decide what is *scanned*; only the rows you tick are
exported. Ticked rows hidden by the filter are exported too (the log says how many).

## [3.2.0] — 2026-10-08

### Added
- **Sheet View Arrange v1.1.0 (V001)** — the "Views in Reading Order" grid is now an advanced grid:
  - **Tick / untick** — every view has a tick box. An unticked view is left out: it stays exactly
    where it is in Revit (grey-hatched in the preview), and the other views are laid out without it.
    Header tick, **Tick all / Untick all / Invert**, a tick box on every group header, and the Space
    bar for the selected rows. Everything starts ticked, so nothing changes until you untick a view.
    Views that are left alone anyway (owned by another user, or pinned while "Move pinned views" is
    off) show a disabled tick and are skipped by the bulk actions.
  - **Filter** — a search box (detail number, view name or view type; several words must all match),
    **Type / Status / Row** pop-ups with counts, a **Show: All / Ticked only / Unticked only** list,
    removable filter tags and "Clear filters". Bulk tick actions act on the *shown* rows only.
  - **Sort** — click a column header (ascending, descending, back to reading order); Shift+click adds
    a second sort. Empty cells ("–") always sort last.
  - **Group by** None / View type / Status / Layout row, with collapsible groups, "Collapse all /
    Expand all" and a "N view(s) · M ticked" summary on each header.
  - The Skipped counter now reads "pinned / owned / unticked", and the status line and warning list
    mention unticked views ("… stay where they are (Unticked) …").

### Changed
- **Sheet View Arrange** — the grid lists every view in reading (detail-number) order, so a view that
  is skipped or unticked keeps its place in the list instead of moving to the bottom; its "#" and
  "Row" show "–".
- **Sheet View Arrange** — the settings file gains a `GroupBy` field (format version 2). Version-1
  files load unchanged and default to no grouping.

**User note:** filtering, sorting and grouping only change what the list shows. A ticked view hidden
by a filter is still arranged (a blue banner under the grid says how many), and the layout order
always stays by detail number. Ticks are remembered across Refresh and Apply but not after the window
is closed; only the "Group by" choice is saved. With nothing unticked the tool behaves exactly as
v1.0.0 (verified against the previous planner on random sheets).

## [3.1.0] — 2026-10-08

### Added
- **Bulk Rename v1.0.0 (V001)** — new tool on the Manage panel that renames many project items at
  once. A "What to rename" list picks the kind of item:
  - **Line styles** (Object Styles > Lines), **line patterns** (the dash and dot patterns CAD users
    call line types), **arrowheads** and **fill patterns** (drafting and model).
  - **Rules** act on the ticked rows that match the filter: find/replace (optionally case sensitive or
    a regular expression with `$1` groups), add or remove a prefix or suffix, clean spaces, spaces to
    underscores, UPPER / lower / Title Case, and numbering with a pattern such as `{name}_{n}` (start,
    step and digits are adjustable). You can also type a new name straight into the grid.
  - **Live status per row**: Ready, Unchanged, Invalid (empty name or a character Revit does not
    allow), Duplicate (two items would get the same name, ignoring case) or Locked. Apply stays off
    until no ticked row has a problem.
  - **Apply** renames everything in one transaction, so one Ctrl+Z undoes the whole run. Swaps
    (A to B and B to A), chains and case-only changes (Dash to DASH) are done in a safe order through
    a temporary name.
  - Revit's built-in line styles, the solid fill pattern and items owned by another user are shown
    dimmed as Locked and never changed. An item that changed, or was taken by another user, since the
    list was loaded is skipped and logged; so is a name Revit refuses.

**User note:** a line style's category name is read-only in the Revit API, so a line style is renamed
through its graphics style. Arrowheads have no category in the API; they are found by their "Arrow Style"
parameter and through the dimension, text and tag types that use them. If a model shows no arrowheads or
Revit refuses a line style rename, the log says so. DWG To DL(P) V014 remembers its line style and hatch
choices by name, so renaming a style it remembers makes that saved choice fall back to its "missing style"
prompt.

## [3.0.0] — 2026-10-08

### Removed
- **Ribbon: every tool now lists only its latest two versions.** Buttons removed from the dropdowns:
  Elevation Sync V003, Edge Element V002, Roof View Focus V002, Scope Box V004, Sheet Placer V222,
  Rearrange V025 / V026, From Links VA006 / VA007 / VA008, Schedule I/O V003 / V004 / V005,
  DWG To DL(P) V011 / V012, By Drain V007.
- **Source folders of superseded versions deleted from the repository** (still in git history), including
  older versions that were already off the ribbon: Detail Line Closed Loop V001, Auto Dim Detail Line V008,
  Floors And Roof From Linked Rooms V011, Via Plan View V004, Annotation Overlap Detection V002,
  ParaManager V003, Workset Renamer V003 / FX03, Workset Manager V012, Worksets & Elements Browser WSEB002,
  Combined Roof Tools V001, Roof Point Comparison V001, Roof Point Elevation Sync V003,
  Ridge By Openings V068, Ridge By Points V057, Multiple Points V001, Roof Edge Vertex Reducer V007,
  Roof Detail Line Intersect V012, Roof From Detail Lines V007, Auto Slope By Point V028 /
  Multi Copies 28 / Ridge V001, Multi-Roof Slope By Drain V010, Roof Type Creator V001, DWG To Lines V005,
  DWG To Detail Lines V011 / V012, Automated Section Placer V001, Plan From Scope Box V004,
  Smart View To Sheet Placer V222, Sheet Auto Rearrange V026, Roof Tag V016, Create Sections V011,
  Roof Edge Around Sections V005, Roof Edge Element Sections V002, Roof View Focus V002,
  Section View Auto Tagger V004, Auto Place Sections V322, Callout To Section V019,
  Reference Section Head Placer V013, Bubble Auto Renumber V006, Section Auto Renamer V024,
  View Auto Renamer V004.
- Kept on disk but **not on the ribbon**: Auto Slope By Drain V007, Creaser Adv V010, Divide Inner Loops V009,
  Inner Loops And Perpendicular V005 and Outer Curve Divider V004. Combined Roof Tools V002 / V003 are built
  on these versions and stop compiling without them. They go when Combined Roof Tools moves to the
  current tool versions.

### Fixed
- **Detail Lines From Links VA010** — its button did nothing: the command class was never added when
  VA010 was introduced on 2026-10-04. The command now exists (same entry checks as VA009, run through
  `ToolGuard`), so VA010 and VA009 both open.

**User note:** Revit ties keyboard shortcuts and Quick Access Toolbar items to a button. Re-assign any you
had on the removed buttons above. The remaining buttons keep their internal names, command classes and
shortcuts. This is a MAJOR release because versions were removed (same as 2.0.0); if you still need one,
it can be restored from git history.

## [2.5.0] — 2026-10-08

### Added
- **DWG To DL(P) V014 (tool 14.0.0)** — new version of the DWG to detail lines tool, with a
  line style / hatch mapping choice:
  - **Single (global):** one global line style and one global hatch apply to every selected layer.
  - **Multiple (per layer):** each layer row has its own line style (lines) or hatch type (hatches);
    rows you don't touch follow the global values. "Apply global to all rows" resets them.
  - The mode, the global picks and per-layer picks are remembered per CAD layer name
    (`%AppData%\Revit26_Plugin\DwgToDlp\mapping.json`, versioned).

  - The "missing line style / hatch type" prompt now also offers **Create all remaining** and
    **Skip all remaining**, so a DWG with many new layers needs one click, not one per layer.
  - A real **progress bar** in the status strip while converting: percent, current layer and
    element count (lines first, then hatches), and a "Done: N placed..." summary at the end.

### Changed
- The **Detail Lines** pulldown in Project Tools is now **DWG To DL(P)**, and its items are labelled
  "DWG To DL(P) V0xx". V014 is listed first; V013, V012 and V011 stay below it. User note: button
  internal names are unchanged, so existing customisations keep working.
- V014 runs through `ToolGuard`, so unexpected errors are logged to `%AppData%\Revit26_Plugin\Logs`.

### Notes
- The global and per-layer dropdowns start on **(Match layer name)**, which is exactly the V013
  behaviour (use the style named after the layer, ask before creating a missing one), so V014
  behaves like V013 until you choose something else.

## [2.4.0] — 2026-10-08

### Changed
- **Ribbon: 17 panels → 13, every button shows its name.** Revit hides button names (and then
  whole panels) when the tab is wider than the window, starting from the right, which left the
  Manage panel icon-only. The tab is now narrower:
  - **Floor Tools** → merged into **Roof Tools** (as "Floor From Rooms").
  - **Sheet Place** → merged into **Sheet Create** (Rearrange, Arrange Views).
  - **Detail Line Create**, **Detail Line Process** and **Dimensions** → one new **Detail Lines**
    panel (From Links, Closed Loop, Line Dims).
  - View Create and View Place no longer end in a large single button: 4 tools stack as 2 + 2
    (`RibbonLayoutHelper.AddStackedButtons`: 4 → 2+2, 5 → 3+2, 7 → 3+2+2).
  - Shorter labels: Combined Roof Tools → Combined Tools, Roof Type Manager → Roof Types,
    Roof From Detail Lines → Roof From Lines, Sections From Lines → From Lines, Section Around
    Edges → Around Edges, Roof View Focus → Roof Focus, Section Head Placer → Head Placer,
    Section View Tagger → View Tagger, Auto Section Placer → Section Placer, Detail Line Closed
    Loop → Closed Loop, Overlap Detection → Overlaps, Worksets & Elements → WS Browser,
    Workset Manager → WS Manager, Workset Renamer → WS Renamer, Workset Renamer (Excel) →
    WS Renamer XL, Delete Line Styles → Del. Line Styles, Schedule Export/Import → Schedule I/O.
  - Internal button names, command classes, versions and tooltips are unchanged.

**User note:** Revit ties keyboard shortcuts and Quick Access Toolbar items to the panel a button
is in. These six buttons changed panel, so re-assign any shortcut or QAT entry you had on them:
Floor From Rooms, Rearrange, Arrange Views, From Links, Closed Loop, Line Dims (was Dimensions →
Detail Lines). All other buttons keep their shortcuts. On a narrow screen or with Windows display
scaling above 100 %, Revit may still hide some names.
## [2.3.4] — 2026-10-08

### Fixed
- **Delete Line Styles v1.0.2 (V001)** — every run failed with "Category is unexpectedly NULL"
  and rolled back, so no line style was ever deleted. The tool read a line style's name after
  deleting it; it now reads everything it needs first and looks each style up fresh. No other
  behaviour change.

## [2.3.3] — 2026-10-08

### Changed
- **Ribbon dropdowns** — every pulldown that lists coexisting versions of a tool (Manage, Roof
  Tools, View Tools, Sheet Tools, Setup, Dimensions, Detail Lines, Floor Tools panels) now lists
  the highest version number first, with every older version below it in descending order. Several
  pulldowns previously listed the "current" version first and a newer rebuild further down (e.g.
  Schedule Export/Import showed V005, V006, V007, V004, V003); they now read highest-to-lowest.
  The pulldown button's own icon is always the highest version's icon.

**User note:** only the dropdown order changed — no button's internal name, command class, or
behaviour changed, and the ribbon button face still shows only the tool name, never a version
number.

## [2.3.2] — 2026-10-08

### Changed
- **Delete Line Styles v1.0.1 (V001)** — has its own ribbon icon (line styles with a red delete
  badge) instead of the Detail Lines icon. No behaviour change.

## [2.3.1] — 2026-10-08

### Fixed
- **Delete Workset v1.0.3 (V001)** — the run failed with "The file-based central model could not
  be reached" whenever central was offline or its path was not reachable from this PC (unmapped
  drive, VPN down, detached or copied model). The tool now deletes the selected worksets you
  already own and skips the rest, with a log line for each, instead of aborting the whole run.

**User note:** when central is unreachable, only worksets already checked out to you (or all
worksets in a detached model) can be deleted. Reconnect and Synchronize with Central to delete
the others.

## [2.3.0] — 2026-10-07

### Added
- **Delete Line Styles v1.0.0 (V001)** — new tool on the Manage panel. Lists every custom line
  style with how many lines use it (model, detail, symbolic and sketch lines, including lines in
  groups and filled-region boundaries). Two modes:
  - **Unused line styles only** (default) — deletes styles no line uses.
  - **All custom line styles** — also deletes used styles; their lines are changed to a
    replacement style you choose (default `<Thin Lines>`) before the style is deleted.

  Revit's built-in line styles are never touched. Styles owned by another user, or whose lines
  are owned by other users, are shown as "Blocked" and skipped. A style is skipped (and left
  unchanged) if any of its lines cannot take the replacement style. Everything runs in one
  transaction, so Ctrl+Z undoes the whole run.

**User note:** edges overridden with the Linework tool cannot be read through the Revit API, so a
style used only there counts as unused; those edges revert to their default style if it is deleted.

## [2.2.2] — 2026-10-07

### Fixed
- **Delete Workset v1.0.2 (V001)** — no workset could ever be selected. The tool treated every
  workset you had not already checked out as "Built-in", and then blocked the one you did own as
  "the only editable workset". Now every user workset is deletable unless another user has it
  checked out ("In use"), some of its elements are owned by other users ("Blocked"), or it is the
  only user workset. The badge tooltip gives the reason.
- Selected worksets are checked out from central automatically when you press Delete Workset;
  any that cannot be checked out are skipped and logged. Revit's own `CanDeleteWorkset` check runs
  before each deletion.
- "Migrate elements to" now lists every workset not being deleted (it only offered "deletable"
  ones). A target is required when a selected workset has elements or is closed; an empty open
  workset can be deleted without one (it used to fail).
- Answering **No** to a per-workset confirmation now skips just that workset instead of rolling
  back the whole run.
- Toolbar buttons (Select All / Clear / Refresh) and "Closed" status pills were unreadable
  (white text on a light background).

**User note:** running the tool now checks the selected worksets out to you in central.
Synchronize with Central afterwards to publish the deletion and release them.

## [2.2.1] — 2026-10-07

### Fixed
- **Delete Workset v1.0.1 (V001)** — the tool crashed on open with "'Border' TargetType does not
  match type of element 'TextBlock'". The metric-strip labels used a tile (Border) style and the
  options separator used a Border style on a `Separator`; both now use the correct styles. No
  behaviour change.

## [2.2.0] — 2026-10-07

### Added
- **Sheet View Arrange v1.0.0 (V001)** — new tool in the Sheet Place panel ("Arrange Views").
  Re-orders the views already on the active sheet by their existing Detail Number (natural
  order: 1, 2, 10 … A1, A2, B1) and lays them out like a reading table: left → right, wrapping
  into rows top → bottom. Each row is spread across the full usable width, rows are spread to
  the full usable height, and views in a row share a bottom line so their titles align. The last
  row can be packed left (default), justified or centred. Views are only moved — never resized,
  rescaled or removed. Usable area = title block inset by margins; live to-scale preview; nothing
  moves if the views don't fit, and Apply is refused if the sheet changed after the preview.
  Pinned views are moved and re-pinned (option); views owned by another user or changed in
  central (Reload Latest needed) are skipped and reported. One Undo step. Settings saved in
  `%AppData%\Revit26_Plugin\SheetViewArrange\settings.json`.

## [2.1.0] — 2026-10-06

### Added
- **Delete Workset v1.0.0 (V001)** — new Manage tool. Select one or more user worksets from a
  data grid (non-deletable built-ins and the last remaining workset are shown greyed out), choose a
  migration target workset, and delete them in a single transaction group. Migratable elements are
  reassigned; view-specific and read-only-partition elements can optionally be hard-deleted. The
  real-time log panel shows per-step progress and a completion summary. Ribbon button added to the
  Manage panel.
- **Export DWG to Folder v1.0.0** — new tool in the Setup › Project Tools panel.
  Scans the active document for all embedded CAD links (`IsLinked = true`) and CAD
  imports, classifies each by source type (link / import) and view category
  (plan / section / drafting / no_views), and exports them to a user-selected folder.
  Linked DWGs are copied directly from their source path; imported DWGs are exported
  from their host view via `Document.Export`.  Optional sidecar `.txt` file per DWG
  records View Name, Associated Sheet, Element ID and Symbol Name.  Options: toggle
  linked / imported sources, per-view-type subfolder checkboxes, sidecar toggle,
  overwrite toggle.  Settings are persisted in
  `%AppData%\Revit26_Plugin\ExportDwgToFolder\settings.json`.

## [2.0.0] — 2026-10-02

### Removed
- Superseded tool versions and their ribbon buttons (only the newest of each tool is kept):
  Detail Lines From Links VA003/VA006, Schedule Export/Import V001–V003, Plan From Scope Box V003,
  Smart View To Sheet Placer V221, Sheet Auto Rearrange V024/V025, DWG To Detail Lines V002,
  Roof Edge Element Sections V001, Roof View Focus V001, Roof Point Elevation Sync V002,
  and the unused WSFL V011 workset tool.
- All `.zip` backup copies from the repository (still in git history).

### Changed
- Ribbon: a button with a single tool now runs it on click, and is no longer a one-item dropdown.
  Dropdowns remain only where they group different tools (By Point, By Drain, Ridge Lines, From Rooms).
- Ribbon labels show the tool name only; the version moved to the tooltip
  ("Name — vX.Y.Z (build Vnnn)"). Internal button names and command classes are unchanged.
- Tools moved from build tags to semantic versions. Starting version = build number
  (e.g. build V004 → 4.0.0); see the table below.

### Added
- Suite-wide error safety net (`ToolGuard`): every command and external-event handler is guarded,
  and unhandled errors from tool windows are caught, so a tool error no longer reaches or crashes Revit.
  Errors are shown in a dialog and written to `%AppData%\Revit26_Plugin\Logs\errors-YYYY-MM-DD.log`.
- Each tool window's title ends with its version, e.g. "Sheet Auto Rearrange — v26.0.0".

### User notes
- Old tool versions are gone from the ribbon. If you relied on one, tell the maintainer before upgrading.
- A failing tool now shows an error dialog naming the tool and the log file — send that log when
  reporting a problem.
- Revit keyboard shortcuts must be reassigned for removed versions and for the 11 tools that moved out
  of a one-item dropdown (Revit keys shortcuts by the button's ribbon path). Other buttons keep theirs.

### Tool versions at 2.0.0

| Tool | Version | Build tag |
|---|---|---|
| Annotation Overlap Detection | 2.0.0 | V002 |
| Auto Dim Detail Line | 8.0.0 | V008 |
| Auto Place Sections | 322.0.0 | V322 |
| Auto Slope By Drain | 7.0.0 | V007 |
| Auto Slope By Drain (Multi-Roof) | 10.0.0 | V010 |
| Auto Slope By Point | 28.0.0 | V028 |
| Auto Slope By Point (Multi Copies) | 28.0.0 | MultiCopies28 |
| Auto Slope By Point (Ridge) | 1.0.0 | V001 |
| Automated Section Placer | 1.0.0 | V001 |
| Batch Link DWG Family | 0.1.0 | Working build |
| Bubble Auto Renumber | 6.0.0 | V006 |
| Callout To Section View Placement | 19.0.0 | V019 |
| Combined Roof Tools | 1.0.0 | V001 |
| Creaser Adv | 10.0.0 | V010 |
| Create Sections From Detail Lines | 11.0.0 | V011 |
| Detail Line Closed Loop | 1.0.0 | V001 |
| Detail Lines From Links | 7.0.0 | VA007 |
| Divide Inner Loops | 9.0.0 | V009 |
| DWG To Detail Lines | 11.0.0 | V011 |
| DWG To Lines | 5.0.0 | V005 |
| Floors And Roof From Linked Rooms | 11.0.0 | V011 |
| Floors And Roof From Linked Rooms (Via Plan View) | 4.0.0 | V004 |
| Inner Loops And Perpendicular | 5.0.0 | V005 |
| Multiple Points (1/2–1/4) | 1.0.0 | V001 |
| Outer Curve Divider | 4.0.0 | V004 |
| ParaManager | 3.0.0 | V003 |
| Plan From Scope Box | 4.0.0 | V004 |
| Reference Section Head Placer | 13.0.0 | V013 |
| Ridge By Openings | 68.0.0 | V068 |
| Ridge By Points | 57.0.0 | V057 |
| Roof Detail Line Intersect | 12.0.0 | V012 |
| Roof Edge Around Sections | 5.0.0 | V005 |
| Roof Edge Element Sections | 2.0.0 | V002 |
| Roof Edge Vertex Reducer | 7.0.0 | V007 |
| Roof From Detail Lines | 7.0.0 | V007 |
| Roof Point Comparison | 1.0.0 | V001 |
| Roof Point Elevation Sync | 3.0.0 | V003 |
| Roof Tag | 16.0.0 | V016 |
| Roof Type Manager | 1.0.0 | V001 |
| Roof View Focus | 2.0.0 | V002 |
| Schedule Export / Import | 4.0.0 | V004 |
| Section Auto Renamer | 24.0.0 | V024 |
| Section View Auto Tagger | 4.0.0 | V004 |
| Sheet Auto Rearrange | 26.0.0 | V026 |
| Smart View To Sheet Placer | 222.0.0 | V222 |
| View Auto Renamer | 4.0.0 | V004 |
| Workset Manager | 12.0.0 | V012 |
| Workset Renamer | 3.0.0 | V003 |
| Workset Renamer (From Excel) | 3.0.0 | FX03 |
| Worksets & Elements Browser | 2.0.0 | WSEB002 |

## [1.0.0] — 2026

### Added
- Initial public release on the Autodesk App Store: 30+ tools across Roof, Floor, View, Sheet,
  Setup and Manage panels.
