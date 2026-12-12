# Roof SSL Note V001 — Design

## Intent and Why

Users need to annotate roofs in plan views with their SSL (Structural Slab Level — bottom
elevation from survey point). Currently there is no tool to place these notes automatically
at a readable offset position, nor to show the relationship between a roof's SSL and the
floor directly underneath it.

## Goals

1. Place a text note on each selected roof in the active plan view at a 60%/40% offset
   position (not exact centre), showing the roof's SSL from survey point.
2. Optionally add TOS (Top of Slab) and FFL (Finished Floor Level) as extra lines in the
   same note — these are user-typed values, not read from the model.
3. Find the floor geometrically directly underneath each roof and read its top elevation
   from survey point.
4. Show a summary table with: row checkbox, Roof Element ID, Roof Type, Area, Roof SSL,
   Floor ID, Floor Type, Floor Top Elevation, Difference (SSL − Floor Top).
5. Let the user copy the table data to the clipboard.
6. Provide 4 default placement positions: Centre (60%/40%), Top-Right, Bottom-Left,
   Bottom-Right.
7. Inside/Outside placement rule: roofs below an area threshold get notes placed outside;
   larger roofs get notes placed inside.
8. Per-row placement dropdown in the datagrid to override the default position.
9. Advanced datagrid: row checkboxes with select/deselect all, search filter, filter pills,
   sortable columns.

## Non-goals

- Reading TOS or FFL from the model (user types them).
- Placing notes on floors.
- Working with linked models (host model only).
- Supporting non-plan views (sections, 3D, etc.).

## Anti-goals

- Placing notes that overlap existing annotations.
- Modifying any roof or floor properties.
- Silently skipping roofs without reporting why.

## Constraints

- Must build on Linux with `dotnet build -p:EnableWindowsTargeting=true`.
- Revit API context rules: no Revit calls on the WPF thread.
- One `Ctrl+Z` undoes the whole placement run (single transaction group).
- Survey point elevation: `doc.ActiveProjectLocation.GetProjectPosition(XYZ.Zero).Elevation`.
- Text note creation: `TextNote.Create(doc, viewId, position, text, noteTypeId)`.

## Scope

Selected roofs only. The user pre-selects roofs in the view, then runs the command.

## UI

Approved in the HTML preview at `Claude/Previews/RoofSSLNote_V001_Window.html`.
Artifact: https://claude.ai/artifact/RTcYrcrp8HaGRCR2dKAU54

### Window layout

- **Settings panel** (left/top): Text Note Type dropdown, TOS checkbox + value input,
  FFL checkbox + value input, 3-line preview, Placement Position radio (4 options),
  Inside/Outside toggle with area threshold input.
- **Data grid** (centre): sortable columns with row checkboxes, search bar, filter pills.
- **Action bar** (bottom): Analyse, Place Notes, Copy Table, Close buttons.
- **Status bar**: progress and summary text.

## Architecture

```
Menu/RoofTools/Annotation/RoofSSLNote_V001/
├── Commands/
│   └── RoofSSLNoteCommand.cs          IExternalCommand entry point
├── Core/
│   ├── Models/
│   │   └── RoofRow.cs                 One row in the data grid
│   └── Services/
│       ├── RoofAnalyzer.cs            Read roofs, compute SSL, find floor below
│       └── TextNotePlacer.cs          Compute position, create TextNote
├── Infrastructure/
│   └── RoofSSLNoteHandler.cs          IExternalEventHandler (WPF→Revit bridge)
└── UI/
    ├── ViewModels/
    │   └── ViewModel_RoofSSLNote.cs   ObservableObject with commands and table
    └── Views/
        └── RoofSSLNoteWindow.xaml      WPF window
```

## Data flow

1. User selects roofs → runs command → window opens with empty grid.
2. User clicks Analyse → ExternalEvent fires → RoofAnalyzer reads selected roofs,
   computes SSL, finds floor below each, returns list of RoofRow.
3. ViewModel populates ObservableCollection → grid shows data.
4. User adjusts settings (TOS, FFL, placement) → clicks Place Notes.
5. ExternalEvent fires → TextNotePlacer creates TextNote for each ticked row.
6. Summary shown in status bar.
