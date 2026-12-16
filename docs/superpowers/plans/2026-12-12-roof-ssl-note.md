# Roof SSL Note V001 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Place text notes on selected roofs showing their SSL (bottom elevation from survey point), with optional TOS/FFL lines, a summary table comparing roof SSL to the floor below, and configurable placement positions.

**Architecture:** Modeless WPF window launched from an IExternalCommand. An ExternalEvent handler bridges WPF commands to the Revit API. RoofAnalyzer reads geometry and elevations; TextNotePlacer creates the notes. ViewModel uses CommunityToolkit.Mvvm with ObservableCollection for the data grid.

**Tech Stack:** .NET 8, WPF, Revit 2026 API, CommunityToolkit.Mvvm, SharedStyles.xaml theme tokens.

**Spec:** `docs/superpowers/specs/2026-12-12-roof-ssl-note-design.md`

## Global Constraints

- Root namespace: `Revit26_Plugin_Revised`; tool namespace: `Revit26_Plugin_Revised.RoofSSLNote.V001`.
- Assembly: `Revit26_Plugin_Revised.dll`; pack URIs use `/Revit26_Plugin_Revised;component/`.
- Every `IExternalCommand.Execute` delegates to `ToolGuard.RunCommand`.
- Every `IExternalEventHandler.Execute` delegates to `ToolGuard.RunHandler`.
- Revit event handlers never unsubscribe from window Closing/Closed — set a flag and let the handler unsubscribe itself.
- Survey point offset: `doc.ActiveProjectLocation.GetProjectPosition(XYZ.Zero).Elevation` (feet, convert to mm × 304.8).
- Build must pass: `dotnet build Revit26_Plugin_Revised.csproj -p:EnableWindowsTargeting=true` with 0 errors.
- Settings under `%AppData%\Revit26_Plugin_Revised\RoofSSLNote\`.
- Single transaction group for all note placements (one Ctrl+Z).
- HTML preview required; already exists at `Claude/Previews/RoofSSLNote_V001_Window.html`.

## Review Focus

1. **No selected roofs:** user runs the command with nothing selected — show a message and return `Result.Cancelled`, never an empty grid with no explanation.
2. **Roof with no floor below:** a roof over open ground has no matching floor — the row should show "—" for floor columns and the difference, and Place Notes should still work for it.
3. **Survey point at non-zero elevation:** the elevation offset must be applied consistently to both roof SSL and floor top elevation, so the difference is correct regardless of the project's survey point.
4. **Active view is not a plan view:** TextNote.Create needs a plan view — guard against section/3D views with a clear message.
5. **Text note type missing:** if the document has no TextNoteType, the dropdown is empty — disable Place Notes and show a message.

---

### Task 1: Models and Enums

**Files:**
- Create: `Menu/RoofTools/Annotation/RoofSSLNote_V001/Core/Models/RoofRow.cs`

**Interfaces:**
- Produces: `PlacementPosition` enum (`Centre`, `TopRight`, `BottomLeft`, `BottomRight`), `RoofRow` class with properties: `ElementId RoofId`, `string RoofType`, `double AreaSqm`, `double SslMm`, `ElementId FloorId`, `string FloorType`, `double? FloorTopMm`, `double? DifferenceMm`, `bool IsSelected`, `PlacementPosition Placement`.

- [ ] **Step 1: Create the folder structure**

```bash
mkdir -p Menu/RoofTools/Annotation/RoofSSLNote_V001/{Commands,Core/Models,Core/Services,Infrastructure,UI/ViewModels,UI/Views}
```

- [ ] **Step 2: Implement `PlacementPosition` enum and `RoofRow` class in `Core/Models/RoofRow.cs`**

`PlacementPosition` has four values: `Centre`, `TopRight`, `BottomLeft`, `BottomRight`.
`RoofRow` is an `ObservableObject` (CommunityToolkit.Mvvm) with `[ObservableProperty]` for `IsSelected` and `Placement`. Other properties are init-only. `AreaSqm` rounds to 2 decimals. `SslMm` and `FloorTopMm` round to 1 decimal. `DifferenceMm` is computed as `SslMm - FloorTopMm` (null when no floor).

- [ ] **Step 3: Build and verify**

```bash
dotnet build Revit26_Plugin_Revised.csproj -p:EnableWindowsTargeting=true
```

- [ ] **Step 4: Commit**

```bash
git add Menu/RoofTools/Annotation/RoofSSLNote_V001/Core/Models/RoofRow.cs
git commit -m "Add RoofRow model and PlacementPosition enum for Roof SSL Note V001"
```

---

### Task 2: RoofAnalyzer Service

**Files:**
- Create: `Menu/RoofTools/Annotation/RoofSSLNote_V001/Core/Services/RoofAnalyzer.cs`

**Interfaces:**
- Consumes: `RoofRow`, `PlacementPosition` from Task 1.
- Produces: `RoofAnalyzer.Analyze(Document doc, ICollection<ElementId> selectedIds) -> List<RoofRow>`.

- [ ] **Step 1: Implement `RoofAnalyzer.Analyze` in `Core/Services/RoofAnalyzer.cs`**

Static method. For each selected ElementId that resolves to a `RoofBase`:
1. Get roof type name from `Element.Name` of the roof's type.
2. Get area from `BuiltInParameter.HOST_AREA_COMPUTED` (sq ft → sq m: × 0.09290304).
3. Get bottom elevation: `BuiltInParameter.ROOF_LEVEL_OFFSET_PARAM` added to the roof's level elevation, then add the survey point offset. Convert feet → mm (× 304.8). This is the SSL.
4. Get the roof's bounding box (`GetBoundingBox(null)`). Use `FilteredElementCollector` to find all `Floor` elements. For each floor, get its bounding box. Find the floor whose XY bounding box overlaps the roof's XY bounding box the most (largest overlap area). If multiple, pick the one with the largest overlap. If none, floor columns are null.
5. For the matched floor: top elevation = floor level elevation + offset param + survey point offset, converted to mm.
6. Build `RoofRow` with `IsSelected = true`, `Placement = PlacementPosition.Centre`.

- [ ] **Step 2: Build and verify**

```bash
dotnet build Revit26_Plugin_Revised.csproj -p:EnableWindowsTargeting=true
```

- [ ] **Step 3: Commit**

```bash
git add Menu/RoofTools/Annotation/RoofSSLNote_V001/Core/Services/RoofAnalyzer.cs
git commit -m "Add RoofAnalyzer: compute SSL and find floor below for Roof SSL Note V001"
```

---

### Task 3: TextNotePlacer Service

**Files:**
- Create: `Menu/RoofTools/Annotation/RoofSSLNote_V001/Core/Services/TextNotePlacer.cs`

**Interfaces:**
- Consumes: `RoofRow`, `PlacementPosition` from Task 1.
- Produces: `TextNotePlacer.Place(Document doc, View view, RoofRow row, ElementId noteTypeId, string text, double areaThresholdSqm, bool useInsideOutside) -> TextNote`.

- [ ] **Step 1: Implement `TextNotePlacer` in `Core/Services/TextNotePlacer.cs`**

Static class with:
- `Place(...)`: gets the roof's bounding box in the view, computes the note position based on `row.Placement`, applies inside/outside logic (if `useInsideOutside` and area < threshold, place outside the bounding box; otherwise inside). Creates the TextNote with `TextNote.Create(doc, view.Id, position, text, noteTypeId)`.
- `ComputePosition(BoundingBoxXYZ bb, PlacementPosition pos, bool outside)`: for Centre: X = bb.Min.X + 0.6 * (bb.Max.X - bb.Min.X), Y = bb.Min.Y + 0.4 * (bb.Max.Y - bb.Min.Y). TopRight: near bb.Max corner. BottomLeft: near bb.Min corner. BottomRight: mix of Max.X and Min.Y. When `outside` is true, offset the position outside the bounding box by a margin.
- `BuildNoteText(double sslMm, bool showTos, string tosValue, bool showFfl, string fflValue)`: builds 1–3 line string like `"SSL: 12500.0"`, `"SSL: 12500.0\nTOS: 12650"`, `"SSL: 12500.0\nTOS: 12650\nFFL: 12800"`.

- [ ] **Step 2: Build and verify**

```bash
dotnet build Revit26_Plugin_Revised.csproj -p:EnableWindowsTargeting=true
```

- [ ] **Step 3: Commit**

```bash
git add Menu/RoofTools/Annotation/RoofSSLNote_V001/Core/Services/TextNotePlacer.cs
git commit -m "Add TextNotePlacer: compute position and create text notes for Roof SSL Note V001"
```

---

### Task 4: ExternalEvent Handler

**Files:**
- Create: `Menu/RoofTools/Annotation/RoofSSLNote_V001/Infrastructure/RoofSSLNoteHandler.cs`

**Interfaces:**
- Consumes: `ToolGuard.RunHandler` from `Shared/Services/ToolGuard.cs`.
- Produces: `RoofSSLNoteHandler : IExternalEventHandler` with `void Queue(Action<UIApplication> work)` and `string GetName()`.

- [ ] **Step 1: Implement `RoofSSLNoteHandler` in `Infrastructure/RoofSSLNoteHandler.cs`**

Follow the `TagToTextHandler` pattern exactly:
- Private `Action<UIApplication> _pending`.
- `Queue(Action<UIApplication> work)` stores the action.
- `Execute(UIApplication app)` calls `ToolGuard.RunHandler(ToolCatalog.RoofSSLNote, app, () => { _pending?.Invoke(app); _pending = null; })`.
- `GetName()` returns `"RoofSSLNoteHandler"`.

- [ ] **Step 2: Build and verify**

```bash
dotnet build Revit26_Plugin_Revised.csproj -p:EnableWindowsTargeting=true
```

- [ ] **Step 3: Commit**

```bash
git add Menu/RoofTools/Annotation/RoofSSLNote_V001/Infrastructure/RoofSSLNoteHandler.cs
git commit -m "Add RoofSSLNoteHandler: ExternalEvent bridge for Roof SSL Note V001"
```

---

### Task 5: ViewModel

**Files:**
- Create: `Menu/RoofTools/Annotation/RoofSSLNote_V001/UI/ViewModels/ViewModel_RoofSSLNote.cs`

**Interfaces:**
- Consumes: `RoofRow`, `PlacementPosition` (Task 1), `RoofAnalyzer` (Task 2), `TextNotePlacer` (Task 3), `RoofSSLNoteHandler` (Task 4).
- Produces: `ViewModel_RoofSSLNote : ObservableObject` with properties and commands for the XAML binding.

- [ ] **Step 1: Implement `ViewModel_RoofSSLNote` in `UI/ViewModels/ViewModel_RoofSSLNote.cs`**

Key members:
- Constructor takes `UIDocument uidoc, RoofSSLNoteHandler handler, ExternalEvent externalEvent`.
- `ObservableCollection<RoofRow> Rows` — the data grid source.
- `ICollectionView RowsView` — filtered/sorted view with search.
- `[ObservableProperty] string searchText` — filters Rows by roof type or element ID.
- `[ObservableProperty] bool selectAll` — toggles all row checkboxes.
- `[ObservableProperty] ElementId selectedNoteTypeId` — text note type dropdown.
- `ObservableCollection<TextTypeItem> NoteTypes` — available TextNoteTypes loaded from the doc.
- `[ObservableProperty] bool showTos`, `[ObservableProperty] string tosValue`.
- `[ObservableProperty] bool showFfl`, `[ObservableProperty] string fflValue`.
- `[ObservableProperty] PlacementPosition defaultPlacement` — 4 radio buttons.
- `[ObservableProperty] bool useInsideOutside`, `[ObservableProperty] double areaThresholdSqm`.
- `[RelayCommand] AnalyzeRoofs()` — queues work on the handler: calls `RoofAnalyzer.Analyze`, populates Rows on the dispatcher.
- `[RelayCommand] PlaceNotes()` — queues work: opens a TransactionGroup, iterates ticked rows, calls `TextNotePlacer.Place` for each, commits.
- `[RelayCommand] CopyTable()` — builds tab-separated text from Rows, copies to clipboard.
- `[ObservableProperty] string summaryText`, `[ObservableProperty] bool isRunning`.
- `TextTypeItem` record: `(ElementId Id, string Name)`.

- [ ] **Step 2: Build and verify**

```bash
dotnet build Revit26_Plugin_Revised.csproj -p:EnableWindowsTargeting=true
```

- [ ] **Step 3: Commit**

```bash
git add Menu/RoofTools/Annotation/RoofSSLNote_V001/UI/ViewModels/ViewModel_RoofSSLNote.cs
git commit -m "Add ViewModel_RoofSSLNote for Roof SSL Note V001"
```

---

### Task 6: XAML Window

**Files:**
- Create: `Menu/RoofTools/Annotation/RoofSSLNote_V001/UI/Views/RoofSSLNoteWindow.xaml`
- Create: `Menu/RoofTools/Annotation/RoofSSLNote_V001/UI/Views/RoofSSLNoteWindow.xaml.cs`

**Interfaces:**
- Consumes: `ViewModel_RoofSSLNote` (Task 5), `SharedStyles.xaml` theme tokens.
- Produces: `RoofSSLNoteWindow : Window`.

- [ ] **Step 1: Implement `RoofSSLNoteWindow.xaml`**

Match the approved HTML preview layout:
- Title bound to `ToolCatalog.RoofSSLNote.Title`.
- Merge `SharedStyles.xaml` via `/Revit26_Plugin_Revised;component/Shared/SharedStyles.xaml`.
- Left panel: Text Note Type ComboBox, TOS CheckBox + TextBox, FFL CheckBox + TextBox, 3-line preview TextBlock, Placement Position RadioButtons (4), Inside/Outside CheckBox + threshold TextBox.
- Centre: DataGrid with columns: CheckBox, Roof ID, Roof Type, Area, SSL, Floor ID, Floor Type, Floor Top, Difference, Placement ComboBox.
- Search TextBar above the grid.
- Bottom: Analyse, Place Notes, Copy Table, Close buttons.
- StatusBar with summary text and progress.
- Use `BrushSurfaceWindow`, `BrushSurfaceCard`, `BrushSurfaceHeader`, `BrushTextPrimary`, `BrushTextSecondary` etc. from SharedStyles.

- [ ] **Step 2: Implement `RoofSSLNoteWindow.xaml.cs` (code-behind)**

Minimal: constructor sets `DataContext` from the passed ViewModel. No Revit API calls.

- [ ] **Step 3: Build and verify**

```bash
dotnet build Revit26_Plugin_Revised.csproj -p:EnableWindowsTargeting=true
```

- [ ] **Step 4: Commit**

```bash
git add Menu/RoofTools/Annotation/RoofSSLNote_V001/UI/Views/
git commit -m "Add RoofSSLNoteWindow XAML for Roof SSL Note V001"
```

---

### Task 7: Command Entry Point + ToolCatalog

**Files:**
- Create: `Menu/RoofTools/Annotation/RoofSSLNote_V001/Commands/RoofSSLNoteCommand.cs`
- Modify: `Shared/Services/ToolCatalog.cs`

**Interfaces:**
- Consumes: `ToolGuard.RunCommand`, `RoofSSLNoteHandler` (Task 4), `ViewModel_RoofSSLNote` (Task 5), `RoofSSLNoteWindow` (Task 6).
- Produces: `RoofSSLNoteCommand : IExternalCommand`, `ToolCatalog.RoofSSLNote` entry.

- [ ] **Step 1: Add `ToolCatalog.RoofSSLNote` entry in `Shared/Services/ToolCatalog.cs`**

```csharp
public static readonly ToolInfo RoofSSLNote = Add("Roof SSL Note", "1.0.0", "V001", "Revit26_Plugin_Revised.RoofSSLNote.V001");
```

Place it alphabetically near existing roof tools.

- [ ] **Step 2: Implement `RoofSSLNoteCommand` in `Commands/RoofSSLNoteCommand.cs`**

Follow the `BaseAndNearestLevelCommand` pattern:
- Static `_window` field.
- `Execute` delegates to `ToolGuard.RunCommand`.
- `ExecuteUnguarded`: validate doc is not null and not a family, validate active view is a plan view (`ViewPlan`), check if window already visible and activate it, otherwise create handler + ExternalEvent + ViewModel + Window, wire `_window.Closed` to null and dispose.
- Guard: if no roofs are selected, show a TaskDialog and return `Result.Cancelled`.

- [ ] **Step 3: Build and verify**

```bash
dotnet build Revit26_Plugin_Revised.csproj -p:EnableWindowsTargeting=true
```

- [ ] **Step 4: Commit**

```bash
git add Menu/RoofTools/Annotation/RoofSSLNote_V001/Commands/RoofSSLNoteCommand.cs Shared/Services/ToolCatalog.cs
git commit -m "Add RoofSSLNoteCommand and ToolCatalog entry for Roof SSL Note V001"
```

---

### Task 8: Ribbon Wiring

**Files:**
- Modify: the ribbon file that contains the RoofTools / Annotation panel (identify the correct file in `Menu/00_Push_Button_Menu_items/Ribbon/`).

**Interfaces:**
- Consumes: `RoofSSLNoteCommand` class name from Task 7.

- [ ] **Step 1: Identify the correct ribbon file**

Search for the panel that holds annotation/tagging tools for roofs. The button's internal name should be `"btnRoofSSLNote"`, label `"Roof SSL\nNote"`, tooltip `ToolCatalog.RoofSSLNote.Tip(...)`, command class `typeof(RoofSSLNoteCommand)`.

- [ ] **Step 2: Add the push button to the ribbon panel**

Follow existing push-button patterns. Use a 32×32 icon if available, or fall back to a text-only button.

- [ ] **Step 3: Build and verify**

```bash
dotnet build Revit26_Plugin_Revised.csproj -p:EnableWindowsTargeting=true
```

- [ ] **Step 4: Commit**

```bash
git add Menu/00_Push_Button_Menu_items/Ribbon/
git commit -m "Wire Roof SSL Note V001 to the ribbon"
```

---

### Task 9: CHANGELOG, Preview Update, Build Verification

**Files:**
- Modify: `CHANGELOG.md`
- Modify: `Revit26_Plugin_Revised.csproj` (bump plugin version)
- Modify: `Claude/Previews/RoofSSLNote_V001_Window.html` (update header comment with final version)

**Interfaces:**
- Consumes: all prior tasks.

- [ ] **Step 1: Bump plugin version in `.csproj`**

Increment MINOR: `8.18.0` → `8.19.0`.

- [ ] **Step 2: Add CHANGELOG entry**

Under `## 8.19.0 — 2026-12-12`:
- Added: Roof SSL Note V001 — places text notes on roofs showing SSL from survey point, with optional TOS/FFL lines and a comparison table to the floor below.

- [ ] **Step 3: Update HTML preview header comment**

Update the version to `1.0.0` and ensure the artifact link is current.

- [ ] **Step 4: Full build verification**

```bash
dotnet build Revit26_Plugin_Revised.csproj -p:EnableWindowsTargeting=true
```

Must pass with 0 errors.

- [ ] **Step 5: Republish the HTML preview as an artifact**

Update and republish to the existing artifact slug.

- [ ] **Step 6: Commit and push**

```bash
git add CHANGELOG.md Revit26_Plugin_Revised.csproj Claude/Previews/RoofSSLNote_V001_Window.html
git commit -m "Roof SSL Note V001: changelog, version bump, preview update"
git push -u origin claude/compassionate-archimedes-ngdb75
```
