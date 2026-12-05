# Inner Loop Divider — V013 (Revit 2026)

Current version: **13.0.0** (`ToolCatalog.InnerLoopDivider`). Release notes are in the repo's `CHANGELOG.md`.

Adds shape-editing points around a roof's openings (drains, rooflights, penetrations) so the slope tools
have vertices to work with.

Bumped from **V012**, which stays in place and on the ribbon (`Menu/RoofTools/Points/InnerLoopDivider_V012`,
namespace `Revit26_Plugin_Revised.InnerLoopDivider.V012`). V012's README is the reference for what the tool
does and how it changed from V011 — none of that changed here.

## What changed from V012

**The window, and only the window.** `UI/Views/InnerLoopDividerWindow.xaml` was rewritten; every other file
is V012's, byte for byte. The ViewModel, the division planner, the loop reader, the shape-point writer, the
external event and the transaction group are unchanged, so the same openings are found, the same points are
planned and the same points are added, in one Undo.

| | V012 | V013 |
|---|---|---|
| Layout | One tall stack in the shell body: tiles, settings card, toolbar, grid, log. On a roof with many openings the grid was the part that got squeezed. | Two columns: the openings grid on the left at full height (`MaxHeightRatio` 0.62), a 330px panel on the right with the tiles, the division settings and the Select All / Clear / Re-analyze buttons. No header zone. |
| Grid columns | Fixed widths of 44–110px, with `Gap (m)` set to `Width="*"` so it took all the slack. | Every column fixed: 44 / 56 / 84 / 96 / 84 / 96 / 72 / 56 / 52 / 58 / 68 px (766px in all). Nothing stretches; a narrowed window scrolls the grid sideways. Headers shortened to fit, full name on a tooltip: *Selected* → *Sel.*, *Perimeter (mm)* → *Perim. (mm)*, *Existing* → *Exist.* |
| Activity log | Always open in the body, about 130px. | Closed when the window opens, behind `LogHeaderToggle` with the line count in the header. Copy All / Copy Selected / Clear unchanged. |
| Metric tiles | `MetricCard` / `MetricLabel` / `MetricNumber*`. | The semantic `MetricTile*` family (SharedStyles v4.0), as the reference windows use. |
| Size | 1000 × 760, minimum the same. | 1180 × 820, minimum 1000 × 640. |

## Wiring

- **Ribbon:** Shape Points panel ▸ **Inner Loops** pulldown, button `Btn_InnerLoopDivider_V013`, first in the
  list (V013, V012, V011, V010), built by `RoofToolsRibbon.Build`.
- **Command:** `Revit26_Plugin_Revised.InnerLoopDivider.V013.Commands.InnerLoopDividerCommand`, through
  `ToolGuard.RunCommand`; the ExternalEvent handler goes through `ToolGuard.RunHandler`.
- **Settings:** none saved.
- **Combined Roof Tools** is not affected: V002 and V003 bind to `InnerLoopDivider.V009`.

## UI preview

`Claude/Previews/InnerLoopTools_Windows.html` — https://claude.ai/artifact/Hxd6LqpeAjQAAZgvQtv7Ms

## Test checklist (Revit 2026)

- Roof with circular, rectangular and irregular openings: every column readable without dragging, all 11
  visible at 1180 wide, horizontal scrollbar when the window is narrowed.
- Count mode and Max spacing mode both replan; a per-row **Points** edit still takes.
- **New** / **Existing** / **Gap** match what Apply does; one Undo.
- "Reset existing offsets to 0 first" off → an existing slope survives; on → flattened in the same Undo step.
- Log closed on open, opens on click; Copy All / Copy Selected / Clear work.
- V012 still opens from the pulldown and behaves as before.
