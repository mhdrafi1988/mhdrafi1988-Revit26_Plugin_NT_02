# Floor Divide Inner Loops — V002

Current version: **2.0.0** (`ToolCatalog.FloorInnerLoopDivider`). Release notes are in the repo's `CHANGELOG.md`.

This is the floor version of **Divide Inner Loops V013** (`Menu/RoofTools/Points/InnerLoopDivider_V013`).
Opening detection (sketch openings and opening cuts in the top faces), division planning and the window are
the same.

Bumped from **V001**, which stays in place and on the ribbon
(`Menu/FloorTools/Points/FloorInnerLoopDivider_V001`).

## What changed from V001

**The window, and only the window** — the same redesign as the roof V013: two columns with the openings grid
on the left at full height and a 330px settings panel on the right, every grid column at a fixed width
(44 / 56 / 84 / 96 / 84 / 96 / 72 / 56 / 52 / 58 / 68 px, nothing stretching), the activity log closed when the
window opens, the semantic `MetricTile*` styles, and 1180 × 820 instead of 1000 × 760. Every other file is
V001's, byte for byte, so the floor pre-checks, the planning and the points written are unchanged.

## Wiring

- **Ribbon:** "Floor Points" panel ▸ **Inner Loops** pulldown (new in plugin 8.8.0), button
  `Btn_FloorInnerLoopDivider_V002` at the top, `Btn_FloorInnerLoopDivider_V001` below it, built by
  `FloorToolsRibbon.BuildPointsPanel` in `Menu/00_Push_Button_Menu_items/Ribbon/FloorRibbon.cs`.
- **Command:** `Revit26_Plugin_Revised.FloorInnerLoopDivider.V002.Commands.InnerLoopDividerCommand` (through
  `ToolGuard.RunCommand`). The ExternalEvent handler goes through `ToolGuard.RunHandler`.
- **Settings:** none saved (same as the roof tool).

## What is different from the roof tool

| Area | Roof tool | Floor V002 |
|---|---|---|
| Element | `RoofBase` | `Floor`, host model, not in a group |
| Pre-checks | none | `Shared/Services/FloorShapeEditChecks`: shape-editing support, group, read-only, borrowed by another user |
| Sketch loops | `FootPrintRoof.GetProfiles()` | `Shared/Services/FloorSketchProfile.GetLoops` (`floor.SketchId`, else the dependent `Sketch`) |

## UI preview

`Claude/Previews/InnerLoopTools_Windows.html` — https://claude.ai/artifact/Hxd6LqpeAjQAAZgvQtv7Ms

## Test checklist (Revit 2026)

- Floor with two circular openings and one opening cut: all three are listed; Apply adds the points, one Undo.
- "Reset existing offsets to 0 first" off: an existing slope is kept.
- A floor in a group cannot be picked; a floor borrowed by another user is refused with the reason.
- Every grid column is readable at 1180 wide; a narrowed window scrolls the grid sideways.
- V001 still opens from the pulldown and behaves as before. The roof tool is unaffected.
