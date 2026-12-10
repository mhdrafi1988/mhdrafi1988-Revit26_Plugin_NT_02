# Section Lines V003 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add V003 of the Section Lines tool with structural element profile tracing, text note placement, and filled region hatches in section views.

**Architecture:** Clone V002 into a new V003 folder, change the namespace from `.V002` to `.V003`, extend the enum/settings/builder/runner/UI to support structural columns/framing profile tracing with per-side control and an adjacency toggle, then add two new writer services (TextNoteWriter, FilledRegionWriter) with shared collision-avoidance logic. Wire V003 into ToolCatalog and the ribbon.

**Tech Stack:** .NET 8, WPF, Revit 2026 API (Autodesk.Revit.SDK NuGet), CommunityToolkit.Mvvm

**Spec:** `docs/superpowers/specs/2026-12-10-section-lines-v003-design.md`

## Global Constraints

- Build command: `dotnet build Revit26_Plugin_Revised.csproj -p:EnableWindowsTargeting=true` — 0 errors.
- Root namespace: `Revit26_Plugin_Revised`. Tool namespace: `Revit26_Plugin_Revised.SectionRoofDetailLines.V003`.
- Assembly: `Revit26_Plugin_Revised.dll` — pack URIs use `/Revit26_Plugin_Revised;component/…`.
- No Revit API calls on the WPF thread; everything goes through `ExternalEvent` / `SectionRoofLinesHandler`.
- One `Ctrl+Z` undoes the whole run (single `TransactionGroup`, assimilated).
- Settings file: `settings_v003.json` in `%AppData%\Revit26_Plugin_Revised\SectionRoofDetailLines\`.
- Every `IExternalCommand.Execute` delegates to `ToolGuard.RunCommand`.
- V002 files are not modified.
- XML doc comments on all public classes and methods added or changed.

## Review Focus

1. **Empty text note fields:** All three `TextNote` inputs empty + `PlaceTextNotes` on → no text notes created, no error. The `TextNoteWriter` must skip empty strings gracefully.
2. **No FilledRegionType in project:** Some templates have none. `FilledRegionWriter` must skip silently and log a note, not throw.
3. **Section with no crop box:** `SectionFrame.Create` returns null for views Revit won't give a crop box. The annotation writers must not be called for those views — the existing `RunOneView` null check covers it, but the new steps must come after it.
4. **Link not loaded:** A structural column/framing element in a link that is not loaded at run time → `ReadProfiles` skips it via the existing `links.TryGetValue` check. The new roles must follow the same path, not a separate one.
5. **Annotation nudge exhaustion:** If a section is packed with annotations and every nudge position is taken, the writer must stop nudging and place at the last attempted position rather than looping forever or throwing.

---

### Task 1: Clone V002 into V003 and re-namespace

**Files:**
- Create: entire `Menu/DetailLines/SectionRoofDetailLines_V003/` tree (copy of V002)
- Modify: `Revit26_Plugin_Revised.csproj` (include the new folder if needed — the wildcard `**/*.cs` already covers it)

**Interfaces:**
- Produces: a compiling V003 folder with namespace `Revit26_Plugin_Revised.SectionRoofDetailLines.V003` throughout; identical behaviour to V002.

- [ ] **Step 1: Copy V002 to V003**

```bash
cp -r Menu/DetailLines/SectionRoofDetailLines_V002 Menu/DetailLines/SectionRoofDetailLines_V003
```

- [ ] **Step 2: Rename namespace from V002 to V003 in every `.cs` and `.xaml` file under V003**

In every `.cs` file: replace `SectionRoofDetailLines.V002` with `SectionRoofDetailLines.V003`.
In the `.xaml` file: replace `SectionRoofDetailLines.V002` with `SectionRoofDetailLines.V003`, and update the `x:Class` attribute.
In the `.xaml.cs` file: replace the namespace.

- [ ] **Step 3: Update settings file name constant**

In `SectionRoofDetailLines_V003/Commands/SectionRoofDetailLinesCommand.cs`: change `SettingsFileName` to `"settings_v003.json"`. Change `ToolCatalog.SectionRoofDetailLinesV002` reference to `ToolCatalog.SectionRoofDetailLinesV003` (the catalog entry is added in Task 7).

- [ ] **Step 4: Update the XAML pack URI**

The XAML `Source="/Revit26_Plugin_Revised;component/Shared/SharedStyles.xaml"` stays as-is (shared resource). No change needed.

- [ ] **Step 5: Build**

Run: `dotnet build Revit26_Plugin_Revised.csproj -p:EnableWindowsTargeting=true`
Expected: 0 errors (the ToolCatalog reference will cause one error — temporarily reference the V002 entry or add a placeholder; this is resolved in Task 7).

- [ ] **Step 6: Commit**

```bash
git add Menu/DetailLines/SectionRoofDetailLines_V003/
git commit -m "feat: clone SectionRoofDetailLines V002 into V003 folder with V003 namespace"
```

---

### Task 2: Extend enums and settings for V003

**Files:**
- Modify: `Menu/DetailLines/SectionRoofDetailLines_V003/Core/Models/Enums.cs`
- Modify: `Menu/DetailLines/SectionRoofDetailLines_V003/Core/Models/SectionRoofLinesSettings.cs`

**Interfaces:**
- Produces:
  - `ElementRole.StructuralColumn`, `ElementRole.StructuralFraming` enum values
  - `StructuralLineMode` enum: `Independent`, `AdjacentToRoof`
  - New settings properties: `DrawStructuralLines` (bool), `StructuralTop` (bool), `StructuralLeft` (bool), `StructuralRight` (bool), `StructuralMode` (StructuralLineMode), `TextNote1` (string), `TextNote2` (string), `TextNote3` (string), `FilledRegionTypeName` (string), `PlaceTextNotes` (bool), `PlaceFilledRegions` (bool)
  - `SectionRoofLinesSettings.StructuralSides()` → `HashSet<ProfileSide>` (like `RoofSides()` but for Top/Left/Right)
  - `Normalize()` migrates version 3 → 4

- [ ] **Step 1: Add enum values in `Enums.cs`**

Add to `ElementRole`:
```csharp
StructuralColumn,
StructuralFraming
```

Add new enum after `SectionSourceKind`:
```csharp
public enum StructuralLineMode { Independent, AdjacentToRoof }
```

- [ ] **Step 2: Add properties and migration in `SectionRoofLinesSettings.cs`**

Add the 11 new properties with defaults from the spec. Add `StructuralSides()` returning a `HashSet<ProfileSide>` from `StructuralTop`, `StructuralLeft`, `StructuralRight`. In `Normalize()`, add a `Version < 4` block that bumps to 4; guard: if `DrawStructuralLines` is on and no structural side is chosen, turn all three on. Null-check the three text note strings. Clamp the `StructuralMode` enum.

- [ ] **Step 3: Build**

Run: `dotnet build Revit26_Plugin_Revised.csproj -p:EnableWindowsTargeting=true`
Expected: 0 errors.

- [ ] **Step 4: Commit**

```bash
git add Menu/DetailLines/SectionRoofDetailLines_V003/Core/Models/
git commit -m "feat(V003): add structural element roles, structural line mode, and V003 settings fields"
```

---

### Task 3: Extend VisibleElementCollector and SectionLineBuilder for structural roles

**Files:**
- Modify: `Menu/DetailLines/SectionRoofDetailLines_V003/Core/Services/VisibleElementCollector.cs`
- Modify: `Menu/DetailLines/SectionRoofDetailLines_V003/Core/Services/SectionLineBuilder.cs`

**Interfaces:**
- Consumes: `ElementRole.StructuralColumn`, `ElementRole.StructuralFraming`, `ProfileSide` (from Task 2)
- Produces:
  - `VisibleElementCollector.RoleOf(Category)` → returns `StructuralColumn` for `OST_StructuralColumns`, `StructuralFraming` for `OST_StructuralFraming`
  - `SectionLineBuilder.BuildStructuralCurves(SectionFrame frame, IEnumerable<CutProfile> profiles, ISet<ProfileSide> sides, double shortCurveFeet, Action<string> onSkipped)` → `List<Curve>`

- [ ] **Step 1: Extend `RoleOf` in `VisibleElementCollector.cs`**

Add two cases to the switch:
```csharp
BuiltInCategory.OST_StructuralColumns => ElementRole.StructuralColumn,
BuiltInCategory.OST_StructuralFraming => ElementRole.StructuralFraming,
```

- [ ] **Step 2: Add `BuildStructuralCurves` in `SectionLineBuilder.cs`**

Same logic as `BuildRoofCurves` — iterate profiles, filter edges by `sides`, clip straight lines to the crop box, skip short curves. This is a direct reuse of the same algorithm, just accepting the structural-side set (Top/Left/Right only, no Bottom).

- [ ] **Step 3: Build**

Expected: 0 errors.

- [ ] **Step 4: Commit**

```bash
git add Menu/DetailLines/SectionRoofDetailLines_V003/Core/Services/
git commit -m "feat(V003): map structural columns/framing to roles, add BuildStructuralCurves"
```

---

### Task 4: Annotation collision avoidance helper

**Files:**
- Create: `Menu/DetailLines/SectionRoofDetailLines_V003/Core/Services/AnnotationNudger.cs`

**Interfaces:**
- Produces: `AnnotationNudger.FindClearPosition(Document doc, View view, Outline targetBox, XYZ nudgeDirection, double nudgeStepFeet, int maxNudges)` → `XYZ` (the offset to apply; `XYZ.Zero` if no nudge needed or max reached)

- [ ] **Step 1: Implement `AnnotationNudger`**

A static class. `FindClearPosition`:
1. Collect existing annotation elements in the view using `FilteredElementCollector(doc, view.Id)` with an `Outline` intersection filter against `targetBox`.
2. If none overlap, return `XYZ.Zero`.
3. Otherwise shift `targetBox` by `nudgeDirection * nudgeStepFeet`, repeat up to `maxNudges` times.
4. Return the cumulative offset applied.

Filter for annotation categories: `TextNote`, `FilledRegion`, `Dimension`, `IndependentTag`, `DetailCurve` (using `BuiltInCategory`).

- [ ] **Step 2: Build**

Expected: 0 errors.

- [ ] **Step 3: Commit**

```bash
git add Menu/DetailLines/SectionRoofDetailLines_V003/Core/Services/AnnotationNudger.cs
git commit -m "feat(V003): add AnnotationNudger for collision avoidance"
```

---

### Task 5: TextNoteWriter service

**Files:**
- Create: `Menu/DetailLines/SectionRoofDetailLines_V003/Core/Services/TextNoteWriter.cs`

**Interfaces:**
- Consumes: `AnnotationNudger.FindClearPosition(…)` (from Task 4), `SectionFrame` (existing)
- Produces: `TextNoteWriter.Write(Document doc, View view, SectionFrame frame, string[] texts, Action<string> onWarning)` → `int` (count of text notes created)

- [ ] **Step 1: Implement `TextNoteWriter`**

A sealed class. `Write`:
1. Filter out null/empty strings from `texts`.
2. If none remain, return 0.
3. Find the view's default `TextNoteType` via `FilteredElementCollector(doc).OfClass(typeof(TextNoteType)).FirstOrDefault()`. If none, log warning and return 0.
4. Compute stacking position: top-left of `frame.BoxMin`/`frame.BoxMax`, offset inward by 10 mm (converted to feet).
5. For each non-empty string, compute target position (stack downward with ~5 mm gap in view coordinates).
6. Build an `Outline` around the target position, call `AnnotationNudger.FindClearPosition`, apply offset.
7. Create `TextNote.Create(doc, view.Id, position, text, textNoteTypeId)`.
8. Return count created.

- [ ] **Step 2: Build**

Expected: 0 errors.

- [ ] **Step 3: Commit**

```bash
git add Menu/DetailLines/SectionRoofDetailLines_V003/Core/Services/TextNoteWriter.cs
git commit -m "feat(V003): add TextNoteWriter with collision avoidance"
```

---

### Task 6: FilledRegionWriter service

**Files:**
- Create: `Menu/DetailLines/SectionRoofDetailLines_V003/Core/Services/FilledRegionWriter.cs`

**Interfaces:**
- Consumes: `AnnotationNudger.FindClearPosition(…)` (from Task 4), `SectionFrame` (existing)
- Produces: `FilledRegionWriter.Write(Document doc, View view, SectionFrame frame, string filledRegionTypeName, Action<string> onWarning)` → `int` (count created, 0 or 2)

- [ ] **Step 1: Implement `FilledRegionWriter`**

A sealed class. `Write`:
1. If `filledRegionTypeName` is null/empty, return 0.
2. Find `FilledRegionType` by name using `FilteredElementCollector(doc).OfClass(typeof(FilledRegionType))` and matching `.Name`. If not found, log warning and return 0.
3. Compute centre of the crop box from `frame.BoxMin`/`frame.BoxMax`, then convert to model coordinates via `frame.FromBox(centre)`.
4. Build two 100×100 mm (converted to feet: `100.0 / 304.8`) rectangles side by side with a 5 mm gap. Each rectangle is a `CurveLoop` of 4 `Line` segments.
5. For each rectangle, build an `Outline` from its corners, call `AnnotationNudger.FindClearPosition`, apply offset to the `CurveLoop`.
6. Create `FilledRegion.Create(doc, filledRegionTypeId, view.Id, new List<CurveLoop> { loop })`.
7. Return 2 on success.

- [ ] **Step 2: Add `FindFilledRegionTypeNames` static helper**

`FindFilledRegionTypeNames(Document doc)` → `List<string>`: collects all `FilledRegionType` names, sorted. Used by the UI picker (Task 9).

- [ ] **Step 3: Build**

Expected: 0 errors.

- [ ] **Step 4: Commit**

```bash
git add Menu/DetailLines/SectionRoofDetailLines_V003/Core/Services/FilledRegionWriter.cs
git commit -m "feat(V003): add FilledRegionWriter with collision avoidance"
```

---

### Task 7: Wire V003 into SectionLineRunner, ToolCatalog and Command

**Files:**
- Modify: `Menu/DetailLines/SectionRoofDetailLines_V003/Core/Run/SectionLineRunner.cs`
- Modify: `Menu/DetailLines/SectionRoofDetailLines_V003/Core/Models/SectionSnapshot.cs` (if `RunReport` lives here — add structural counters)
- Modify: `Shared/Services/ToolCatalog.cs`
- Modify: `Menu/DetailLines/SectionRoofDetailLines_V003/Commands/SectionRoofDetailLinesCommand.cs`

**Interfaces:**
- Consumes: `BuildStructuralCurves(…)` (Task 3), `TextNoteWriter.Write(…)` (Task 5), `FilledRegionWriter.Write(…)` (Task 6), settings fields (Task 2)
- Produces:
  - `RunReport.StructuralDrawn` (int) — new counter
  - `ToolCatalog.SectionRoofDetailLinesV003` — `Add("Section Roof Detail Lines", "3.0.0", "V003", "Revit26_Plugin_Revised.SectionRoofDetailLines.V003")`
  - V003 command references `ToolCatalog.SectionRoofDetailLinesV003`
  - `LoadSettings()` reads `settings_v003.json`, falls back to V002's `settings_v002.json`

- [ ] **Step 1: Add `StructuralDrawn`, `TextNotesCreated`, `FilledRegionsCreated` to `RunReport`**

Three `int` properties, same pattern as `RoofsDrawn` and `WallsDrawn`.

- [ ] **Step 2: Extend `RunOneView` in `SectionLineRunner`**

After the existing wall-lines block, add:

**Structural lines block:**
1. Collect `ReadProfiles` for `ElementRole.StructuralColumn` and `ElementRole.StructuralFraming` (and `ElementRole.Wall` when `StructuralMode == Independent`), using the same `ReadProfiles` method.
2. If `StructuralMode == AdjacentToRoof`, filter with the existing adjacency logic (reuse `MinDistance` against `roofsForAdjacency`).
3. Call `_builder.BuildStructuralCurves(frame, profiles, structuralSides, shortCurve, onSkipped)`.
4. Write via `_writer.Write(doc, view, curves, wallStyle, settings.SkipExistingLines, onWarning)` (shares wall line style).
5. Update counters.

**Text notes block:**
If `settings.PlaceTextNotes`, call `new TextNoteWriter().Write(doc, view, frame, new[] { settings.TextNote1, settings.TextNote2, settings.TextNote3 }, onWarning)`.

**Filled regions block:**
If `settings.PlaceFilledRegions`, call `new FilledRegionWriter().Write(doc, view, frame, settings.FilledRegionTypeName, onWarning)`.

- [ ] **Step 3: Add ToolCatalog entry**

In `Shared/Services/ToolCatalog.cs`, after `SectionRoofDetailLinesV002`:
```csharp
public static readonly ToolInfo SectionRoofDetailLinesV003 = Add("Section Roof Detail Lines", "3.0.0", "V003", "Revit26_Plugin_Revised.SectionRoofDetailLines.V003");
```

- [ ] **Step 4: Update V003 Command**

In `SectionRoofDetailLinesCommand.cs`:
- `SettingsFileName` = `"settings_v003.json"`
- Reference `ToolCatalog.SectionRoofDetailLinesV003`
- `LoadSettings()`: read own file; if `Version < 4`, fall back to V002's `settings_v002.json`, then normalize

- [ ] **Step 5: Build**

Expected: 0 errors.

- [ ] **Step 6: Commit**

```bash
git add Menu/DetailLines/SectionRoofDetailLines_V003/Core/Run/ Menu/DetailLines/SectionRoofDetailLines_V003/Commands/ Shared/Services/ToolCatalog.cs
git commit -m "feat(V003): wire structural lines, text notes, filled regions into runner; add ToolCatalog entry"
```

---

### Task 8: Update ViewModel for V003 features

**Files:**
- Modify: `Menu/DetailLines/SectionRoofDetailLines_V003/UI/ViewModels/ViewModel_SectionRoofDetailLines.cs`
- Modify: `Menu/DetailLines/SectionRoofDetailLines_V003/UI/ViewModels/ViewModel_SectionRoofDetailLines.Run.cs`
- Modify: `Menu/DetailLines/SectionRoofDetailLines_V003/UI/ViewModels/ElementTreeNodes.cs`
- Modify: `Menu/DetailLines/SectionRoofDetailLines_V003/UI/Converters/SectionRoofLinesConverters.cs`

**Interfaces:**
- Consumes: `StructuralLineMode` enum, settings fields (Task 2), `FilledRegionWriter.FindFilledRegionTypeNames(…)` (Task 6)
- Produces: ViewModel properties bound by the XAML (Task 9):
  - `DrawStructuralLines` (bool), `StructuralTop` (bool), `StructuralLeft` (bool), `StructuralRight` (bool) — `[ObservableProperty]`
  - `StructuralMode` (StructuralLineMode) — `[ObservableProperty]`
  - `StructuralSidesNote` (string, computed)
  - `TextNote1`, `TextNote2`, `TextNote3` (string) — `[ObservableProperty]`
  - `PlaceTextNotes`, `PlaceFilledRegions` (bool) — `[ObservableProperty]`
  - `FilledRegionTypeName` (string) — `[ObservableProperty]`
  - `FilledRegionTypeOptions` — `ObservableCollection<string>`
  - `StructuralTypesTicked` (int) — for the header card

- [ ] **Step 1: Add observable properties to `ViewModel_SectionRoofDetailLines.cs`**

Add `[ObservableProperty]` fields for all 11 new settings. Add `StructuralSidesNote` computed property (same pattern as `RoofSidesNote`). Add `FilledRegionTypeOptions` collection, populated in `Apply()` from `FilledRegionWriter.FindFilledRegionTypeNames(doc)` (passed through the snapshot or read during command init). Add `StructuralTypesTicked` and wire it in `RefreshCards()`.

- [ ] **Step 2: Initialize from settings in the constructor**

Same pattern as the existing roof/wall fields: read from `_settings` into the backing fields.

- [ ] **Step 3: Save to settings in `SaveSettings()`**

Write all new properties back to `_settings` before the `SettingsService.Save` call.

- [ ] **Step 4: Update `CurrentSettings()` in the `.Run.cs` partial**

Add all new settings fields to the `SectionRoofLinesSettings` initializer.

- [ ] **Step 5: Update `ReadReport` to show structural/text note/filled region counts**

Add the new counters to the summary log line.

- [ ] **Step 6: Update `ElementTreeNodes.cs` and converters**

In `BuildTreeNodes`: the `RoleOrder` switch needs entries for `StructuralColumn` (2) and `StructuralFraming` (3), with `Listed` moving to 4. The `ElementRoleChipConverter` and `ElementRoleBrushConverter` need cases for the two new roles. `TickRoofsAndWalls` → rename or extend to also tick structural types (or add a separate `TickStructural` command).

- [ ] **Step 7: Update `CanCreate` and `Create` in `.Run.cs`**

`CanCreate`: also allow creation when structural types are ticked (even without roof types, if `StructuralMode == Independent`).
`Create`: collect `TickedTypes(ElementRole.StructuralColumn)` and `TickedTypes(ElementRole.StructuralFraming)`, add to `selected`, adjust validation messages.

- [ ] **Step 8: Build**

Expected: 0 errors.

- [ ] **Step 9: Commit**

```bash
git add Menu/DetailLines/SectionRoofDetailLines_V003/UI/
git commit -m "feat(V003): add ViewModel properties for structural lines, text notes, filled regions"
```

---

### Task 9: Update XAML for V003 UI

**Files:**
- Modify: `Menu/DetailLines/SectionRoofDetailLines_V003/UI/Views/SectionRoofDetailLinesWindow.xaml`

**Interfaces:**
- Consumes: all ViewModel properties from Task 8

- [ ] **Step 1: Add header card for Structural Types**

Insert a sixth metric card (or replace the existing 5-column layout with 6 columns) showing `StructuralTypesTicked`.

- [ ] **Step 2: Add "Structural Lines" group in the right panel**

Below the existing wall controls, add:
- Master toggle checkbox: `IsChecked="{Binding DrawStructuralLines}"`
- Sub-panel (enabled when master is on):
  - "Sides to draw" label
  - WrapPanel with Top/Left/Right checkboxes bound to `StructuralTop`/`StructuralLeft`/`StructuralRight`
  - `StructuralSidesNote` hint text
  - "Mode" label with two radio buttons (GroupName `StructuralMode`):
    - "Independent" bound via `EnumMatch` to `StructuralLineMode.Independent`
    - "Adjacent to roof" bound via `EnumMatch` to `StructuralLineMode.AdjacentToRoof`
  - Hint text: "Independent draws on any ticked element. Adjacent to roof draws only when near a ticked roof."

- [ ] **Step 3: Add "Annotations" group in the right panel**

Below the structural lines group:
- "Text Notes" sub-header with master toggle: `IsChecked="{Binding PlaceTextNotes}"`
- Three `TextBox` inputs bound to `TextNote1`, `TextNote2`, `TextNote3`, enabled when `PlaceTextNotes` is on. Placeholder text: "Text note 1", etc.
- "Filled Regions" sub-header with master toggle: `IsChecked="{Binding PlaceFilledRegions}"`
- ComboBox bound to `FilledRegionTypeName`, `ItemsSource="{Binding FilledRegionTypeOptions}"`, enabled when `PlaceFilledRegions` is on. Same `StylePicker` base style.

- [ ] **Step 4: Update window subtitle**

Change the `Subtitle` on `ToolWindowShell` to reflect V003 capabilities:
"List the sections — this sheet, the whole model, or your selection — then draw profiles of roofs, walls, columns and framing, and place text notes and hatches"

- [ ] **Step 5: Update `Version` binding**

Change `{x:Static svc:ToolCatalog.SectionRoofDetailLinesV002}` to `{x:Static svc:ToolCatalog.SectionRoofDetailLinesV003}`.

- [ ] **Step 6: Build**

Expected: 0 errors.

- [ ] **Step 7: Commit**

```bash
git add Menu/DetailLines/SectionRoofDetailLines_V003/UI/Views/
git commit -m "feat(V003): update XAML with structural lines, text notes, and filled regions UI"
```

---

### Task 10: Ribbon, CHANGELOG, HTML preview and project housekeeping

**Files:**
- Modify: `Menu/00_Push_Button_Menu_items/Ribbon/DetailLInesRibbon.cs`
- Modify: `CHANGELOG.md`
- Modify: `README.md` (ribbon table)
- Modify: `Claude/Revit26_Plugin_Md Files/Claude/RIBBON_AND_ICONS.md`
- Modify: `Revit26_Plugin_Revised.csproj` (`<Version>` bump)
- Create: `Claude/Previews/SectionRoofDetailLines_V003_Window.html`

**Interfaces:**
- Consumes: `ToolCatalog.SectionRoofDetailLinesV003` (Task 7)

- [ ] **Step 1: Add V003 to the ribbon dropdown**

In `DetailLInesRibbon.cs`, add a `sectionLinesV003` `PushButtonData`:
- Internal name: `"Btn_SectionRoofDetailLines_V003"`
- Label: `"Section Lines"`
- Class: `"Revit26_Plugin_Revised.SectionRoofDetailLines.V003.Commands.SectionRoofDetailLinesCommand"`
- Tooltip: `ToolCatalog.SectionRoofDetailLinesV003.Tip("Everything in V002, plus …")`
- Same icon as V002.

Update the pulldown: V003 on top (supplies the icon), V002 second (`"Section Lines (V002)"`), V001 third (`"Section Lines (classic)"`). Use `RibbonLayoutHelper.WirePulldownButton` with V003 first.

- [ ] **Step 2: Bump plugin version in `.csproj`**

Increment the minor version (e.g. `8.16.0` or whatever the next version is — check the current `<Version>` and increment).

- [ ] **Step 3: Add CHANGELOG entry**

Under the new version heading: `Section Roof Detail Lines V003 (3.0.0)` — Added: structural column/framing profile tracing with per-side control, adjacency mode toggle, 3 text note annotations, 2 filled region hatches with collision avoidance.

- [ ] **Step 4: Update README.md ribbon table**

Add V003 entry in the Section Lines row.

- [ ] **Step 5: Update `RIBBON_AND_ICONS.md`**

Add V003 to the Detail Lines panel layout table.

- [ ] **Step 6: Create HTML preview**

Create `Claude/Previews/SectionRoofDetailLines_V003_Window.html`: a static mock-up showing the V003 window with the new structural lines group, text note inputs, filled region picker, and header cards. Mark new sections with a green "NEW" tag. Publish as a claude.ai Artifact.

- [ ] **Step 7: Final build**

Run: `dotnet build Revit26_Plugin_Revised.csproj -p:EnableWindowsTargeting=true`
Expected: 0 errors.

- [ ] **Step 8: Commit**

```bash
git add Menu/00_Push_Button_Menu_items/Ribbon/DetailLInesRibbon.cs CHANGELOG.md README.md Claude/ Revit26_Plugin_Revised.csproj
git commit -m "feat: Section Roof Detail Lines V003 (3.0.0) — structural lines, text notes, filled regions (plugin vX.Y.Z)"
```
