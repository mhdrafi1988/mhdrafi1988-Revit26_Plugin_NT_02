# SloperPro

**SloperPro** is a Revit productivity add-in focused on building envelope workflows: roof and floor slope automation,
section/sheet management, workset organisation, and detail line tools.

## Compatibility

| SloperPro | Revit |
|---|---|
| 6.x (current: 6.37.0) | 2026 |
| 2.0.0 | 2026 |
| 1.0.0 | 2026 |

## Ribbon

SloperPro adds four ribbon tabs. Panels are listed left to right, in the order `App.cs` builds them.
A **▸ slide-out** is the arrow on a panel's title bar; the tools listed after it sit in the slide-out.
Where a tool has several versions, its button is a dropdown listing the newest version first.

**Rafi_Pro_Roof** (Roof modelling)

| Tab | Panel | Tools |
|---|---|---|
| Rafi_Pro_Roof | Roof Slope | By Point · By Drain · Points & Slope · Roof Slope Builder (V002, V001) |
| Rafi_Pro_Roof | Shape Points | Inner Loops · Outer Curve · Line Intersect · Loops + Perp. ▸ slide-out: Vertex Reducer · Multi Points · Shape From Link |
| Rafi_Pro_Roof | Roof Tools | Creaser Adv · Roof Tag · Shape From Link |
| Rafi_Pro_Roof | Roof Edit | Name Builder · Island Splitter · Merge Roofs · Split Roof |
| Rafi_Pro_Roof | Roof Plan View | Island Splitter |
| Rafi_Pro_Roof | Roof Compare | Comparison · Elevation Sync |
| Rafi_Pro_Roof | Roof Insulation | EPS 2D Pattern |
| Rafi_Pro_Roof | Roof Utilities | Combined Tools · Ridge Lines · Roof Types |

**Rafi_Pro_Floors** (Floor modelling + Waterproofing)

| Tab | Panel | Tools |
|---|---|---|
| Rafi_Pro_Floors | Floor Create | Floor From Rooms |
| Rafi_Pro_Floors | Floor Slope | By Drain · By Point (By Point, Ridge, Multi Copies) · Points & Slope |
| Rafi_Pro_Floors | Floor Points | Inner Loops ▾ · Outer Curve · Line Intersect · Loops + Perp. ▾ · Vertex Reducer · Multi Points · Shape From Link |
| Rafi_Pro_Floors | Floor Lines | Crease By Openings · Crease By Points · Floor Creaser |
| Rafi_Pro_Floors | Floor Edit | Floor Types · Name Builder · Floor Tag · Comparison · Elevation Sync · Floor EPS |
| Rafi_Pro_Floors | Floor Views | Floor Around Edges · Floor Edge Element · Floor Focus |
| Rafi_Pro_Floors | Waterproofing | Wet Area Waterproofing (V003, V002) |

**Rafi_Pro_Model** (Model management)

| Tab | Panel | Tools |
|---|---|---|
| Rafi_Pro_Model | Coordination | Void Openings · Base Level to Parameter · Base and Nearest Level |
| Rafi_Pro_Model | Manage | Overlaps (V007, V006) · Overlap Report · ParaManager · Shared Params · Schedule I/O · Link Check ▸ slide-out: Del. Line Styles · Bulk Rename · Bulk Delete · Tracker ID |
| Rafi_Pro_Model | Worksets | WS Browser · WS Creator · WS Renamer ▸ slide-out: WS Renamer XL · Delete Workset |
| Rafi_Pro_Model | Memory | WS Memory · Link Memory |
| Rafi_Pro_Model | DWG Tools | DWG To DL(P) · Export DWG · DWG Manager · DWG Statistics |
| Rafi_Pro_Model | Family Tools | Batch Link DWG · DWG To Lines |
| Rafi_Pro_Model | QA | Model Change Tracker |

**Rafi_Pro_Docs** (Documents)

| Tab | Panel | Tools |
|---|---|---|
| Rafi_Pro_Docs | View Create | From Lines · Around Edges · Edge Element ▸ slide-out: Roof Focus · Isolated Section |
| Rafi_Pro_Docs | View Place | Place Sections · Callout To Section · Head Placer · View Tagger |
| Rafi_Pro_Docs | View Manage | Plan Region Manager |
| Rafi_Pro_Docs | View Rename | Bubble Renumber *button* · Section Renamer *button* · Auto Renamer *button* |
| Rafi_Pro_Docs | Sheet Create | Scope Box · Sheet Placer · Section Placer · Sections To Sheet · Combine Sheets ▸ slide-out: Rearrange (V032, V031, V030, V029, V028) · Arrange Views · Scope Box From Lines |
| Rafi_Pro_Docs | Sheet Edit | Text Replace · Align & Distribute |
| Rafi_Pro_Docs | Tagging | Tag To Text · Align Spot Elevations · Align to Detail Line · Distribute Spot Elev. · Quick Align split buttons: Vertical · Horizontal (each lists tags, ends, bends) · to Tag (ends, bends, bends horizontal, bends vertical) · Quick Distribute split buttons: Vertical · Horizontal (each lists tags, ends, bends) |
| Rafi_Pro_Docs | Detail Lines | From Links · Closed Loop · Line Dims · Line Manager · Section Lines (V003, V002, V001) |

## Features

### Roof slope
- **Auto Slope By Point**: slope a roof's shape points down to drain points you pick. V033 adds optional ridge
  lines between drain groups; V034 lets you set the on-roof path check spacing and projection tolerance. The dropdown also has the Ridge and Multi Copies variants.
- **Auto Slope By Drain (Multi-Roof)**: pick one or more roofs and slope each one down to the drain openings in its
  sketch, with circle markers, Excel export and `AutoSlope_*` parameters.
- **Roof Points & Slope**: shape points around openings, perpendicular to the boundary, at mid/quarter points and in
  long gaps, the ridges between drains, then the slope, in one window and one Undo.
- **Roof Slope Builder** (new in 7.3.0, own button on the Roof Slope panel): one command for every selected footprint
  roof. Adds opening-corner, perpendicular, ridge and curve points, then sets each point to slope x distance to its
  nearest drain. Ridges between drains are watershed lines or saddles (diamond crickets). Options are remembered.
  **V002** (new in 7.4.0, first in the Roof Slope Builder dropdown) also draws the ridge lines (detail lines, or a
  line-based detail family that falls back to detail lines) and marks the ridge points with circles in the plan view;
  **Find ridges only** draws them without changing the roofs.

### Floor slope (new in 6.31.0)
- **Floor Slope By Drain**: the floor version of Auto Slope By Drain. Drains are openings in the floor sketch and
  drain families (Plumbing Fixtures) on the floor.
- **Floor Slope By Point**: the floor version of Auto Slope By Point, with optional ridge lines.
- **Floor Slope By Point (Ridge)** (new in 6.33.0): the floor version of Auto Slope By Point (Ridge). Lifts the
  ridge points between drain groups so every point drains at the given slope.
- **Floor Slope By Point (Multi Copies)** (new in 6.33.0): the floor version of Auto Slope By Point (Multi Copies).
  One sloped copy of the floor per slope, each on its own workset.
- **Floor Points & Slope** (new in 6.33.0): the floor version of Roof Points & Slope. Shape points around
  openings, ridges between drain openings, then slope by drain, in one window and one Undo.
- All of them refuse floors that are in a group, borrowed by another user or can't be shape-edited. They ask before sloping
  a floor whose type has no Variable layer, because the whole slab would tilt.

### Floor shape points (new in 6.34.0)
- The **Floor Points** panel has floor versions of every Shape Points tool: Inner Loops, Outer Curve, Line
  Intersect, Loops + Perpendicular, Vertex Reducer, Multi Points and Shape From Link. Same windows and options as
  the roof tools; they refuse floors that are in a group, borrowed by another user or can't be shape-edited.
  Inner Loops and Loops + Perpendicular are dropdowns (8.8.0): V002 with the redesigned window on top, V001 below.
- **Floor Shape From Link** sets each shape point from the linked floors' top surface. Because a floor's level +
  offset is its top, "Subtract host floor thickness" is off by default.

### Floor crease lines (new in 6.35.0)
- **Floor Crease Lines By Openings / By Points**: the floor versions of Ridge By Openings and Ridge By Points.
  They draw the crease (ridge) lines midway between the drains, as shape points + split lines and/or detail lines.
- **Floor Creaser**: the floor version of Creaser Adv. It places detail items along a sloped floor's creases and
  only reads the floor.

### Floor types, names, tags and checks (new in 6.36.0)
- **Floor Type Manager, Floor Name Builder**: export and create floor types from Excel; bulk-rename floor types with
  INS / SLP / MAT codes.
- **Floor Tag**: spot elevations on a floor's top face at its shape points.
- **Floor Point Comparison, Floor Point Elevation Sync**: compare two floors' shape-point heights, and copy heights
  between matching points (asks before changing a floor type with no Variable layer).

### Floor views and insulation (new in 6.37.0)
- **Floor Views** panel (Floors tab since 7.26.0): **Floor Edge Around Sections**, **Floor Edge Element Sections** and
  **Floor View Focus**, the floor versions of the roof section and view-focus tools.
- **Floor EPS** (Floor Edit panel): the floor version of Tapered EPS 2D Pattern. It draws the tapered insulation
  layout as a 2D detail pattern for a floor with a single outer loop.

### Roof shape points, editing and checks
- **Inner Loops, Outer Curve, Line Intersect, Loops + Perpendicular**: divide and intersect roof loops into shape points.
- **Vertex Reducer, Multi Points (1/2–1/4)**: simplify roof edges and add mid/quarter points.
- **Roof Shape From Link**: set each shape point to the linked roof's top-surface elevation.
- **Creaser Adv, Roof Tag**: crease lines on roofs, and roof tagging.
- **Roof Name Builder, Island Roof Splitter**: bulk-rename roof types and instances with INS/SLP/MAT codes, and
  split a sloped roof into one roof per closed detail-line island.
- **Merge Roofs** (Roof Edit panel): select several footprint roofs and create one new roof from their combined outline
  (outer boundary and interior loops). It checks for overlap, crossing edges and gaps first; the original roofs are kept.
- **Split Roof** (Roof Edit panel): split one footprint roof into several along straight detail or model lines. Check previews
  the pieces and their areas; each piece keeps the slopes of the edges it came from. The original roof is kept unless you tick delete.
- **Roof Point Comparison, Elevation Sync**: compare and sync roof point elevations.
- **Tapered EPS 2D Pattern**: draw the tapered EPS board layout as detail lines on a plan view.
- **Ridge By Openings / By Points, Combined Roof Tools, Roof Type Manager** (Roof Utilities panel).

### Floors from rooms
- **Floors And Roof From Linked Rooms** (Floors tab ▸ Floor Create ▸ Floor From Rooms): create floors or a roof from rooms in linked
  models, directly or through a plan view.

### Views and sections
- **Sections From Detail Lines, Section Around Edges, Edge Element Sections**: create sections from detail lines and
  roof edges.
- **Roof View Focus, Isolated Section**: focus views on roof extents; make one 3D view of the selected elements with a
  section box turned parallel to their largest side.
- **Place Sections, Callout To Section, Section Head Placer, Section View Tagger**: place and tag section views.
- **Plan Region Manager** (View Manage panel): list the plan regions of a plan view (or all plan views) as Visible and Hidden; hide, unhide, select or delete them, delete all hidden ones or restore them.
- **Bubble Renumber, Section Renamer, View Auto Renamer**: batch renumber and rename.

### Tagging
- **Tag To Text**: copy spot elevations, coordinates, slopes and tags into text notes with leaders.
- **Align Spot Elevations**: line spot elevation tags up in a column or row, onto detail lines, or with the end or
  bend point of a tag you click. The Quick Align buttons do it in one click with the last-used settings.
  **Quick Align Bends to Tag Horizontal / Vertical** always line the bend points up in a row / column with a clicked tag.
  **Distribute Spot Elev.** spaces them evenly or at a fixed gap along their column or row; the Quick Distribute
  buttons do that in one click.

### Sheets
- **Plan From Scope Box, Smart View To Sheet Placer, Automated Section Placer, Sections To Sheet**: create plans and
  place views and sections on sheets.
- **Scope Box From Detail Lines** (new in 8.6.0, Sheet Create slide-out): pick the detail line that sets out a plan
  area and get a scope box on it — centred on the line, turned to its angle, named from a pattern. A closed loop of
  lines gives one box covering the loop. Revit's API cannot create or resize a scope box, so the new box is a copy of
  a template box already in the model and carries its width and height; the Fit column says whether that covers what
  you picked, and a template that falls short blocks the row until you tick *Place anyway*. Crop mode instead crops
  the active view to the loop exactly, at any size or shape. Nothing is created until Create, one Undo step per box.
- **Sheet Auto Rearrange, Sheet View Arrange**: rearrange sheet layouts.
  Sheet Auto Rearrange V029 adds Align & Distribute: views line up on shared row / column lines and spread
  across the usable area. V030 is the same engine in a redesigned window: large live preview, quick layouts
  and settings in three tabs. V031 adds an Order tab: drag groups and views into order, keep your order or
  best fit, place each view-type group in a new row, beside the one before, in a side strip or a corner, and
  save the order as presets. V032 adds a Titles tab: views are packed with their titles, every title can sit
  at one standard position under its view, title lines can match the view width, and a row's titles can share
  one baseline.
- **Sheet Text Replace**: find and replace text notes on a sheet (in the views you tick) or in a single view; started from a view, it asks whether to work on that view alone. The preview grid filters, groups by view, sorts on any heading, shows optional Matches / Size / Note id columns, takes several rows at once (Space ticks them) and copies or exports the shown rows as a table.
- **Sheet Views Combine** (Combine Sheets): list the views of two sheets in one grid, grouped by sheet and view type,
  and move the ticked ones onto one sheet (either sheet, another sheet or a new one) with the packing layout.
  Legends are copied to the same spot.
- **Wet Area Waterproofing**: find wet rooms (toilets, baths, kitchens…) in the model and its links, repair their
  outlines and add a waterproofing roof on top of the slab under each one; then a cropped plan per room with up to
  6 cuts (doors, drains, corners, fixtures), each placed as a reference section to a drafting view or as a callout
  detail view. Room grid with level buttons, column filters and multi-column sort; Excel report of every run.
  (Sheets and the print set follow.)
  **V003 (3.0.0)** redesigns it as four steps (Find rooms · Roof · Mapping · Review & run) and adds the
  **Mapping**: pick the categories to load from the host and the links, then map category → type → cut →
  Section, Callout, Ref. Section or Ref. Callout → the view it points to. The choices are remembered.

### DWG and families
- **DWG To DL(P), DWG To Lines**: convert DWGs to detail lines and hatches.
- **Export DWG to Folder, DWG Manager, DWG Statistics**: export, list, clean up and report CAD links and imports.
- **Batch Link DWG Family**: link DWGs into families in a batch.

### Detail lines
- **Detail Lines From Links, Detail Line Closed Loop, Auto Dim Detail Line**: generate detail lines from linked
  elements, close open loops, and dimension detail lines.
- **Detail Line Manager**: find, clean up and join detail lines, and rename line styles.
- **Section Roof Detail Lines**: the tool lists every element a set of sections shows — host model and each
  loaded link — then traces the cut profile of the roofs you tick and draws a line over the visible height of the
  walls beside them, in the sections themselves. Pick which sides of a roof's cut to draw (top, bottom, left,
  right) and which face of a wall (nearer the roof, both, left or right). Up to 10 sections in one run, one Undo step.
  V002 drops the need for the sections to be on a sheet: list them from the active sheet, from the whole model, or
  from what is selected in the project browser, with a tick box for whether sections already placed on a sheet are
  listed at all. Its grid sorts, filters and groups, shows each section's sheet, detail number, scale, crop and
  status, and says per section what the last run did. V001 (*Section Lines (classic)*) is unchanged on the dropdown.

### Manage, worksets and memory
- **Annotation Overlap Detection**: find overlapping text notes, tags, room tags and dimensions, then move them
  apart. V006: By priority, with a recommended order (dimensions stay, text notes move first), presets and your own
  order; also Move Up, Move Down or Distribute. Runs in plans, sections, elevations, drafting views, legends and sheets.
- **Annotation Overlap Report**: report-only list of overlapping annotations of every type on the active view or a
  batch of views and sheets, with zoom to pair and Excel export.
- **ParaManager, Shared Parameter Studio, Schedule Export / Import**.
- **Link Version Checker**: status of RVT links, including ACC Desktop Connector and Autodesk Docs cloud links.
- **Delete Line Styles, Bulk Rename, Bulk Delete, Tracker ID**: clean up, rename and bulk-delete styles and patterns, and give elements a
  permanent tracker ID.
- **Worksets & Elements Browser, Workset Creator, Workset Renamer (also from Excel), Delete Workset**.
- **WS Memory**: remember which worksets are open as named sets, then reopen the model with exactly those worksets.
- **Link Memory** (dropdown): V002 remembers which links (Revit, IFC, CAD, point clouds, images/PDF) the active view
  and its related views, or a print set, show, loads them back in one click, and exports the list to Excel.
  *Link Memory (classic)* (V001) remembers which Revit links are loaded as named sets.

### Coordination
- **Void Openings** (in development): openings for MEP through structure. So far: choose the structural model and
  the MEP model (the active model or a Revit link) and their categories, with element counts, set the opening
  clearance rules (offset per MEP category and size range, saved between sessions), and **Analyze**: it finds where
  MEP passes through structure and lists the opening sized for each place, with zoom, highlight and approve / reject.
  Nothing in the model is changed yet; void placement and cutting follow.
- **Base Level to Parameter**: writes each element's base level and base offset to a text instance parameter as
  "Level 02 (+450)" (offset in mm). Lists the active view's model elements or the whole host model, checks the
  target parameter first (name, data type, binding, shared parameter file, categories, ownership), and can create
  the parameter as a shared instance Text parameter. One transaction; Ctrl+Z undoes it. The value can be the level
  name only or level name + offset in one of several patterns (or a custom one); elements already up to date are not rewritten.
- **Base and Nearest Level**: for **any level-based model element**. Reads each element's own level and offset,
  works out its real base elevation (level elevation + offset), finds the project level nearest that elevation,
  and writes four parameters: base level name and nearest level name as Text, base offset and nearest offset as
  **Length**, so schedules sort and total them. The nearest level can be the closest in either direction (default),
  the closest at or below, or the closest at or above; candidates default to building-storey levels only, and a
  tolerance in mm treats near-zero differences as zero. Each parameter is picked from the project or created as a
  shared instance parameter bound to the three categories. Pre-checks a–g run before anything is written.
  A separate, opt-in **Re-host to Nearest Level** action sets each element's level and offset together, so the
  element keeps its elevation and nothing moves; it skips shape-edited floors and roofs, grouped elements,
  read-only reference levels and elements owned by other users, and one Ctrl+Z undoes the whole thing.
  Elements are read in three tiers. Tier 1 has a level and an offset measured from it (walls, floors,
  ceilings, roofs, structural columns and framing, MEP curves, stairs, families on a level): all four
  parameters are written and it can be re-hosted. Tier 2 measures its offset from the host rather than the
  level (doors, windows, face-hosted families) and Tier 3 has a read-only Schedule Level only; both get
  their two level names with the offset slots left empty, and are never re-hosted. The Categories grid lists
  whatever the model holds with per-tier counts and presets, and opens on Roofs, Floors and Walls.

## Installation

1. Download the latest release from the [Autodesk App Store](https://apps.autodesk.com).
2. Run the installer. It registers the add-in for Revit 2026 automatically.
3. Open Revit. The two SloperPro tabs appear in the ribbon.

## Version History

See [CHANGELOG.md](CHANGELOG.md) for the full history and per-tool versions.

### 7.16.1 — 2026-11-16
- **Wet Area Waterproofing 1.1.1**: fixed the "Refresh is being deferred" error when the room list refreshes.

### 7.16.0 — 2026-11-16
- **Align Spot Elevations 1.10.0**: Quick Align Bends to Tag Vertical (bend points in a column with a clicked tag).

### 7.14.0 — 2026-11-16
- **Align Spot Elevations 1.9.0**: Quick Align Bends to Tag Horizontal (bend points in a row with a clicked tag).

### 6.37.0 — 2026-11-03
- New **Floor Views** panel (Documents tab; on the Floors tab since 7.26.0) and **Floor EPS** on Floor Edit.

### 6.36.0 — 2026-11-03
- New **Floor Edit** panel: Floor Types, Name Builder, Floor Tag, Comparison and Elevation Sync.

### 6.35.0 — 2026-11-03
- New **Floor Lines** panel: Floor Crease Lines By Openings, By Points, and Floor Creaser.

### 6.34.0 — 2026-11-03
- New **Floor Points** panel: floor versions of the seven Shape Points tools.

### 6.33.0 — 2026-11-03
- **Floor Slope** panel: new Ridge and Multi Copies tools (in the By Point pulldown) and Floor Points & Slope.

### 6.32.0 — 2026-11-03
- **Align Spot Elevations 1.6.0**: line bend / end points up with a clicked tag; Quick Align Ends / Bends to Tag.

### 6.31.0 — 2026-11-02
- New **Floor Slope** panel: Floor Slope By Drain and Floor Slope By Point.

### 2.0.0 — 2026-10-02
- One button per tool; superseded tool versions removed
- Every tool now reports errors instead of failing silently, and shows its version in the window title

### 1.0.0 — 2026
- Initial public release on Autodesk App Store
- 30+ tools across Roof, Floor, View, Sheet, Setup, and Manage panels

## License

© 2026 MuhammedRafi. All rights reserved.
