# Floor Inner Loops And Perpendicular — V002

Current version: **2.0.0** (`ToolCatalog.FloorInnerLoopsAndPerpendicular`). Release notes are in the repo's
`CHANGELOG.md`.

This is the floor version of **Inner Loops And Perpendicular V008**
(`Menu/RoofTools/Points/InnerLoopsAndPerpendicular_V008`). Loop detection, perpendicular points and the window
are the same. **As on roofs, it resets every shape point to 0 when it opens**, so run it before sloping.

Bumped from **V001**, which stays in place and on the ribbon
(`Menu/FloorTools/Points/FloorInnerLoopsAndPerpendicular_V001`).

## What changed from V001

**The window, and only the window** — the same redesign as the roof V008: two columns with both grids on the
left and a 330px settings panel on the right, every grid column at a fixed width (shapes grid
56 / 76 / 100 / 116 / 72, points grid 48 / 68 / 76 / 86 / 150 / 104 / 104, nothing stretching), **Group
proximity (mm)** now editable, the activity log closed when the window opens, the semantic `MetricTile*`
styles, and 1180 × 820 instead of 1000 × 820. Every other file is V001's, byte for byte.

## Wiring

- **Ribbon:** "Floor Points" panel ▸ **Loops + Perp.** pulldown (new in plugin 8.8.0), button
  `Btn_FloorInnerLoopsAndPerpendicular_V002` at the top, `Btn_FloorInnerLoopsAndPerpendicular_V001` below it,
  built by `FloorToolsRibbon.BuildPointsPanel` in `Menu/00_Push_Button_Menu_items/Ribbon/FloorRibbon.cs`.
- **Command:** `Revit26_Plugin_Revised.FloorInnerLoopsAndPerpendicular.V002.Commands.InnerLoopsAndPerpendicularCommand`
  (through `ToolGuard.RunCommand`). The ExternalEvent handler goes through `ToolGuard.RunHandler`.
- **Settings:** none saved (same as the roof tool).

## What is different from the roof tool

| Area | Roof tool | Floor V002 |
|---|---|---|
| Element | `RoofBase` | `Floor`, host model, not in a group |
| Pre-checks | none | `Shared/Services/FloorShapeEditChecks`: shape-editing support, group, read-only, borrowed by another user |
| Pick | any element, then checked | `Shared/Services/FloorPickFilter` |

## UI preview

`Claude/Previews/InnerLoopTools_Windows.html` — https://claude.ai/artifact/Hxd6LqpeAjQAAZgvQtv7Ms

## Test checklist (Revit 2026)

- Floor with two rectangular openings: both produce perpendicular candidates; Generate then Apply places the
  same points V001 places on the same floor.
- A circular opening is logged and skipped at Generate.
- A floor in a group cannot be picked; a floor borrowed by another user is refused with the reason.
- Both grids show every column at 1180 wide and scroll sideways when the window is narrowed.
- V001 still opens from the pulldown and behaves as before. The roof tool is unaffected.
