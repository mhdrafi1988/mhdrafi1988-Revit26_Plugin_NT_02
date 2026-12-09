# Inner Loops And Perpendicular — V008 (Revit 2026)

Current version: **8.0.0** (`ToolCatalog.InnerLoopsAndPerpendicular`). Release notes are in the repo's
`CHANGELOG.md`.

Lists a roof's inner loops, then casts perpendicular points from the loop sides to the roof border and adds
them as shape points.

Bumped from **V007**, which stays in place and on the ribbon
(`Menu/RoofTools/Points/InnerLoopsAndPerpendicular_V007`, namespace
`Revit26_Plugin_Revised.InnerLoopsAndPerpendicular.V007`).

## What changed from V007

**The window, and only the window.** `UI/Views/InnerLoopsAndPerpendicularWindow.xaml` was rewritten; every
other file is V007's, byte for byte. The ViewModel, `PerpendicularPointService`, `RoofGeometryService`, the
engine, the external event and the transaction handling are unchanged.

| | V007 | V008 |
|---|---|---|
| Layout | One tall stack: tiles, toolbar, shapes grid, tolerance + Generate card, points grid, log. | Two columns: both grids on the left (`MaxHeightRatio` 0.32 each), a 330px panel on the right with the tiles, the perpendicular settings, Generate and the selection buttons. No header zone. |
| Grid columns | Both grids ended in `Width="*"` (*Selected*, *Elevation (mm)*). | Every column fixed. Shapes grid 56 / 76 / 100 / 116 / 72; points grid 48 / 68 / 76 / 86 / 150 / 104 / 104. A narrowed window scrolls sideways. |
| Group proximity | `GroupProximityMm` existed in the ViewModel at 500mm but the window never showed it. | Editable in the sidebar, under Tolerance. |
| Activity log | Always open in the body. | Closed when the window opens, behind `LogHeaderToggle` with the line count in the header. |
| Metric tiles | `MetricCard` / `MetricLabel` / `MetricNumber*`. | The semantic `MetricTile*` family (SharedStyles v4.0). |
| Size | 1000 × 820, minimum the same. | 1180 × 820, minimum 1000 × 640. |

## Wiring

- **Ribbon:** Shape Points panel ▸ **Loops + Perp.** pulldown, button
  `Btn_InnerLoopsAndPerpendicular_V008`, first in the list (V008, V007, V006), built by `RoofToolsRibbon.Build`.
- **Command:** `Revit26_Plugin_Revised.InnerLoopsAndPerpendicular.V008.Commands.InnerLoopsAndPerpendicularCommand`,
  through `ToolGuard.RunCommand`; the ExternalEvent handler goes through `ToolGuard.RunHandler`.
- **Settings:** none saved.
- **Combined Roof Tools** is not affected: V002 and V003 bind to `InnerLoopsAndPerpendicular.V005`.

## UI preview

`Claude/Previews/InnerLoopTools_Windows.html` — https://claude.ai/artifact/Hxd6LqpeAjQAAZgvQtv7Ms

## Test checklist (Revit 2026)

- Roof with one circular and two rectangular openings: the circular one is logged and skipped at Generate,
  the rectangular ones produce candidates.
- Generate then Apply places the same points V007 places on the same roof.
- Changing Group proximity changes how pool points cluster, and is logged.
- Both grids show every column at 1180 wide and scroll sideways when the window is narrowed.
- Log closed on open; Copy All / Copy Selected / Clear work.
- V007 still opens from the pulldown and behaves as before.
