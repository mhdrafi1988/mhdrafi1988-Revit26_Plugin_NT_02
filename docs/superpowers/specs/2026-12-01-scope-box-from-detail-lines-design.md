# Scope Box From Detail Lines — Design (V001)

**Date**: 2026-12-01
**Tool**: new — Scope Box From Detail Lines V001 (`ToolCatalog` 1.0.0)
**Plugin**: 8.5.0 → 8.6.0 (MINOR: new tool). Written against 8.1.0 and planned as 8.2.0; main reached 8.5.0 while this was being built, and 8.2.0 went to Base and Nearest Level 1.1.3, so the number moved on the merge.

## Intent

Setting out plan areas is done with detail lines in a plan view — the lines are already drawn, at the
right place and the right angle. Turning each one into a scope box is then manual: draw the box by
eye, rotate it, rename it. This tool takes the picked line (or loop) and places the scope box on it,
so the boxes line up with the setting-out and feed **Plan From Scope Box V006** (6.2.0) directly.

## The API constraint this design is built around

Checked against `Autodesk.Revit.SDK 2026.0.0.9999` (`ref/net8.0/RevitAPI.xml`, `RevitAPI.dll`):

- There is **no `ScopeBox` type and no creation method** in the Revit 2026 API. A scope box cannot be
  made from nothing, and its X/Y extents cannot be set.
- What exists is the category `OST_VolumeOfInterest` and these `BuiltInParameter`s:
  `VOLUME_OF_INTEREST_NAME`, `VOLUME_OF_INTEREST_VIEWS_VISIBLE`, `VOLUME_OF_INTEREST_HEIGHT`,
  `VIEWER_VOLUME_OF_INTEREST_CROP` (on a view), `DATUM_VOLUME_OF_INTEREST` (on a grid/level).
- `ElementTransformUtils.CopyElement(Document, ElementId, XYZ)`, `.MoveElement(...)` and
  `.RotateElement(Document, ElementId, Line, double)` all exist and take no scale.
- `ViewCropRegionShapeManager.SetCropShape(CurveLoop)` exists — an arbitrary crop shape *is* possible.
- `PostableCommand.ScopeBox` exists in `RevitAPIUI`, so Revit's own Scope Box command can be launched,
  but no coordinates can be fed into it.

**Therefore**: every scope box this tool makes is a **copy of a template scope box already in the
model**, moved and rotated onto the line. Its width and height are the template's. The tool's job is
to place, orient, name and report fit — not to size.

What the user gets is a **real scope box**, not a stand-in: it appears in Properties with a Name, can
be assigned to views (`VIEWER_VOLUME_OF_INTEREST_CROP`) and to grids and levels
(`DATUM_VOLUME_OF_INTEREST`), and Plan From Scope Box collects it like any hand-drawn box. Only its
X/Y size is inherited rather than chosen.

## Goals

- Pick detail line(s) in a plan view; get a scope box per line, centred on the line, its long axis
  along the line.
- Pick a closed loop of detail lines; get one scope box covering the loop, rotated to the loop's
  dominant direction, with the leftover margin reported per side.
- Choose the template scope box from a dropdown that lists every scope box in the model with its
  size in mm, and flag which templates cover the picked extent.
- Name the new boxes from a pattern, with collision handling (Revit requires unique scope box names).
- Second mode: **crop the active view to the loop** with `SetCropShape`, for the cases where an exact,
  non-rectangular area matters more than having a scope box object.
- Nothing is created until **Create** is pressed; everything rolls back together on failure.

## Non-goals

- Resizing a scope box, or creating one from scratch — not possible in the API (see above).
- Changing the template scope box, or any existing box or view.
- 3D section boxes, grid/level scope box assignment (`DATUM_VOLUME_OF_INTEREST`), sheet creation —
  Plan From Scope Box already owns the downstream work.
- Model lines, detail arcs as a single-line pick, lines picked in a section/elevation/drafting view.

## Anti-goals

- Silently placing a box that is smaller than the area the user set out. Under-coverage is a visible
  per-row warning, never a quiet success.
- Guessing a template when the model has several. The user picks; the tool only recommends.
- Touching `VIEWER_VOLUME_OF_INTEREST_CROP` on existing views.

## Flow

1. **Command** (`ToolGuard.RunCommand`) opens the modeless window; the ViewModel creates its
   `ExternalEvent` inside the command's API context, as `PlanFromScopeBoxCommand` does.
2. Window opens with the template dropdown filled (read-only `FilteredElementCollector` over
   `OST_VolumeOfInterest`, sizes from `get_BoundingBox(null)` in mm) and the active view's name and
   level in the header.
3. **Pick Detail Lines** → external event → `uiDoc.Selection.PickObjects(ObjectType.Element,
   DetailCurveSelectionFilter, "Select detail lines, then click Finish")`. Same filter shape as
   `DetailLineClosedLoop.V003` (`elem is DetailCurve dc && dc.CurveElementType == CurveElementType.DetailCurve`).
4. The picked set is classified in `Core` (no Revit types beyond curve data):
   - **Loop** — endpoints join within tolerance → one planned box from the loop's oriented bounding box.
   - **Separate lines** — one planned box per line, centred on the line's midpoint, long axis along it.
   - A mix reports per-line and places per-line.
5. The grid fills with planned rows: source line id, length, angle, template, fit (`fits` /
   `short by N mm`), margin per side, proposed name, status. Nothing in the model has changed yet.
6. **Create** → external event → one `TransactionGroup` "Scope Box From Detail Lines", one
   `Transaction` per planned box:
   `CopyElement(doc, templateId, XYZ.Zero)` → `MoveElement` by (target centre − template centre) →
   `RotateElement` about the vertical line through the target centre by the planned angle →
   set `Element.Name`. Any row that fails rolls back its own transaction, is reported, and the rest
   continue; the group commits what succeeded.
7. **Crop mode** (radio, loop pick only): no scope box. One transaction sets
   `view.GetCropRegionShapeManager().SetCropShape(loop)` and `CropBoxActive`/`CropBoxVisible` on the
   active view, after confirming the overwrite of any existing crop shape.
8. Footer log gets a line per row; **Create → Close** per the UI standard.

## Geometry (`Core`, pure, testable)

- `LineTarget`: midpoint, direction, length from one curve.
- `LoopTarget`: oriented bounding box of a closed loop — dominant direction from the longest edge,
  centre and extent in that frame.
- `RotationNormalizer`: angle folded into (−90°, 90°] so a box is never placed upside down, and the
  template's longer side is put along the target's longer side.
- `TemplateFit`: template extent vs target extent → `Fits` / `ShortByMm` per axis, plus margin per
  side; recommends the smallest template that covers the target.
- `NameResolver`: pattern with `{n}` (sequence, zero-padded), `{level}`, `{view}`; existing scope box
  names are passed in, collisions get a `-2`, `-3` suffix; result validated as non-empty and unique.

## Settings

`%AppData%\Revit26_Plugin_Revised\ScopeBoxFromDetailLines\settings.json` through the shared
`SettingsService<T>`: last template name, name pattern, loop tolerance (default 5 mm), mode,
"one box per line" flag. Versioned field from the start (`SettingsVersion = 1`), per the backward
compatibility rules.

## Validation and errors

Refused before any transaction, each with a message in the window:

- Active view is not a `ViewPlan` — detail lines are view-specific, and only in a plan does the
  line's X/Y map to model X/Y.
- No scope box in the model → "Draw one scope box once (View ▸ Scope Box) at the size you need, then
  re-run. This tool copies it; the API cannot size a scope box." Offer a button that posts
  `PostableCommand.ScopeBox` so the user can draw it without leaving the dialog.
- Document is read-only / not modifiable; active workset not editable.
- Picked curve is an arc, or shorter than the loop tolerance.
- Template is checked out by another user (`WorksharingUtils.GetCheckoutStatus`) — read is fine for a
  copy, but report it if the copy fails.
- Template extent does not cover the target: row warns, and Create is allowed only with the
  "place anyway" checkbox ticked.

Unexpected failures go through `ToolGuard.Report` to `%AppData%\Revit26_Plugin_Revised\Logs`.
No `DocumentChanged`/`ViewActivated` subscription is needed, so the API-context rule for event
handlers does not come up.

## Files (new)

`Menu/Sheet/ScopeBoxFromDetailLines_V001/`, namespace `Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001`:

```
Commands/ScopeBoxFromDetailLinesCommand.cs
Core/Models/{PlannedScopeBox,ScopeBoxTemplate,TargetFrame,CreationResult,ScopeBoxFromDetailLinesSettings}.cs
Core/Geometry/{LineTarget,LoopTarget,RotationNormalizer}.cs
Core/Services/{TemplateScanner,LoopAssembler,TemplateFit,NameResolver}.cs
Core/Engine/ScopeBoxPlacementEngine.cs
Infrastructure/ExternalEvents/{ScopeBoxFromDetailLinesEventHandler,ScopeBoxRequest}.cs
Infrastructure/SelectionFilters/DetailCurveSelectionFilter.cs
Infrastructure/Settings/SettingsService.cs
UI/ViewModels/ViewModel_ScopeBoxFromDetailLines.cs
UI/Views/ScopeBoxFromDetailLinesWindow.xaml(.cs)
```

View model named `ViewModel_ScopeBoxFromDetailLines` per the naming convention (not `MainViewModel`).

## Changes to existing files

1. `Shared/Services/ToolCatalog.cs` — `ScopeBoxFromDetailLines = Add("Scope Box From Detail Lines",
   "1.0.0", "V001", "Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001")`.
2. `Menu/00_Push_Button_Menu_items/Ribbon/SheetToolsRibbon.cs` — `PushButtonData`
   `"Btn_ScopeBoxFromDetailLines_V001"`, label "Scope Box From Lines", tooltip
   `ToolCatalog.ScopeBoxFromDetailLines.Tip(...)`. **Decided (owner, 2026-12-01)**: the button goes
   **into the Sheet Create panel's existing slide-out**, as a third item in the second list passed to
   `RibbonLayoutHelper.AddStackedButtonsWithSlideOut` — `{ rearrangePulldownData, viewArrangeV001,
   scopeBoxFromLinesV001 }`. The five visible items are unchanged, and no new slide-out is added
   (the panel's one slide-out already exists). Three slide-out items make one stacked column.
3. `Resources/Icons/SheetTools/ScopeBoxFromDetailLines_16.png` + `_32.png`, embedded as resources.
4. `Claude/Revit26_Plugin_Md Files/Claude/RIBBON_AND_ICONS.md` — layout table.
5. `README.md` — Ribbon section.
6. `CHANGELOG.md` — 8.6.0 entry, Added, with the note that box size comes from the template.
7. `Revit26_Plugin_Revised.csproj` — `<Version>8.6.0</Version>`.
8. `Claude/Previews/ScopeBoxFromDetailLines_V001_Window.html` — published as an Artifact, link in the
   header comment and the PR description.

## Tests

`Tests/ScopeBoxFromDetailLines.Tests` (`dotnet test Tests/ScopeBoxFromDetailLines.Tests`), Core only:

- midpoint/direction/length from a line; zero-length rejected
- loop assembly: closed within tolerance, open by more than tolerance, duplicate endpoints
- oriented bounding box of a rotated rectangle, of an L-shaped loop, of a loop with one long edge
- rotation normalisation at 0°, 45°, 90°, 91°, 179°, −45°
- template fit: exact, covers with margin, short on one axis, short on both; smallest-covering pick
- name pattern tokens, zero padding, collision suffixes, unique against a supplied name list

## To verify in Revit before building (no Revit on the build container)

The API surface above is read from the SDK; these are behaviours only a real model can confirm.
Each has a fallback if it fails:

1. `CopyElement` on an `OST_VolumeOfInterest` element returns a working scope box. *If not: the tool
   cannot exist in this form — fall back to crop mode only.*
2. `RotateElement` rotates a scope box. *If not: place axis-aligned and report the angle for the user
   to rotate by hand.*
3. `MoveElement` moves a scope box. *If not: as above, placement by hand.*
4. `Element.Name = "..."` renames it inside the same transaction. *If not: use
   `VOLUME_OF_INTEREST_NAME` directly.*
5. Whether `VOLUME_OF_INTEREST_HEIGHT` ("Height") is **settable** on a scope box. *If it is, the Z
   extent becomes a field in the dialog — a real gain, since only X/Y would then come from the
   template. If not, drop it.*
6. Whether the copy inherits "Views Visible" from the template, and whether that matters downstream.

## Left to the builder

- Default loop tolerance (propose 5 mm, as Merge Roofs uses).
- Default name pattern (propose `SB-{n}` with `{n}` padded to 2).
- Whether the fit recommendation picks the smallest covering template or the closest by area
  (propose smallest covering; it is the one that never loses setting-out).
- Whether crop mode works on the active view or on a duplicate (propose active view, with the
  overwrite confirm; a duplicate is one checkbox away if the owner prefers it).

---

## As built (1.0.0, plugin 8.6.0, 2026-12-04)

Built as specified above, with these deviations, each for a reason:

1. **`TemplateScanner` moved to `Infrastructure/Revit/`.** The test project links `Core/**/*.cs` and builds for
   plain `net8.0` with no Revit reference (the pattern `Tests/MergeRoofs.Tests` set), so Core has to be
   Revit-free. Everything that touches a `Document` now lives in `Infrastructure/Revit/`: `TemplateScanner`,
   `CurveCollector` (references → Revit-free segments, arcs reported and dropped), `ScopeBoxPlacer` (the copy,
   move, rotate and rename) and `ViewCropApplier`.
2. **No per-tool `SettingsService`.** The shared `SettingsService<T>` already does exactly what the spec
   described; the tool uses it directly with the folder name `ScopeBoxFromDetailLines`.
3. **Core grew its own small value types** — `Pt2`, `Units`, `CurveSegment`, `TargetFrame`, `FitResult`,
   `PlanResult`, `CreationResult` — so no Revit type (`XYZ`, `ElementId`, `Curve`) crosses into Core. Element ids
   travel as `long`.
4. **The height probe is in.** `ScopeBoxPlacer` reads `VOLUME_OF_INTEREST_HEIGHT` after each placement and logs
   whether it is writable, without writing it. That answers verification item 5 from a real model on the first
   run, instead of leaving it a guess. Nothing else changed about the vertical extent.
5. **Ribbon**: the button went into the Sheet Create slide-out as decided, third after Rearrange and Arrange Views.

Defaults chosen, from "Left to the builder":

- Loop tolerance **5 mm** (as Merge Roofs uses).
- Name pattern **`SB-{n}`**, `{n}` padded to 2.
- Fit recommendation: **smallest covering** template (`TemplateFit.RecommendSmallestCovering`).
- Crop mode works on the **active view**, after checking `ViewCropRegionShapeManager.CanHaveShape`.

State of the work:

- `dotnet build Revit26_Plugin_Revised.csproj -p:EnableWindowsTargeting=true` — **0 errors**, no new warnings.
- `dotnet test Tests/ScopeBoxFromDetailLines.Tests` — **55 passed, 0 failed**.
- Preview published: <https://claude.ai/artifact/XEpiDznvrsDwzGTQboagcU>
- **Still unverified on a live model**: the six behaviours above. Items 1–3 (copy, move, rotate a scope box) are
  the go/no-go; each has its fallback written into `ScopeBoxPlacer` (a failure is reported per row and that row's
  transaction rolls back alone).

### Merged with main, 2026-12-04

`main` gained four commits during the build (Model Change Tracker V001 and 1.2.0, Roof Detail Line Intersect
14.2.1, Base and Nearest Level 1.1.3) and reached plugin **8.5.0**, taking the 8.2.0 number this work had claimed.
`origin/main` was merged into the branch and the five shared files resolved: the plugin version became **8.6.0**,
the CHANGELOG entry was retitled and moved above main's, and `ToolCatalog.cs` kept both new tools' entries.
Nothing in the tool's own code changed. Build and tests re-run after the merge.
