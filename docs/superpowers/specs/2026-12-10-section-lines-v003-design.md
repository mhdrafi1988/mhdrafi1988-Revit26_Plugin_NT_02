# Section Lines V003 — Design

## Intent and Why

The Section Lines tool (SectionRoofDetailLines) draws detail lines on section views by
tracing elements' cut profiles. V002 handles roofs (per-side profile tracing) and walls
(vertical line adjacent to a roof). Users working with linked structural models need the
same profile-tracing capability for **walls, structural columns, and structural framing
from linked files**, with per-side control. They also need **text note annotations** and
**filled-region hatches** placed automatically in each section view as part of the same run.

## Goals

1. Trace cut profiles of walls, structural columns, and structural framing on user-chosen
   sides (top, left, right), with shared checkboxes across all three categories.
2. Let the user toggle between "independent" mode (draw on any ticked element) and
   "adjacent to roof" mode (current wall behaviour: only when near a ticked roof).
3. Place 3 user-typed text notes, stacked vertically, in every ticked section view.
4. Place 2 side-by-side 100×100 mm filled regions at the centre of every ticked section
   view, using a user-selected `FilledRegionType` saved in settings.
5. Avoid overlapping existing annotations: nudge new text notes and hatches if needed.

## Non-goals

- Changing V002's behaviour or settings format.
- Drawing lines on host-model elements that are not walls, structural columns, or
  structural framing (other categories stay "Listed").
- Per-category side checkboxes (one shared set covers walls, columns, and framing).

## Anti-goals

- Silently placing annotations on top of existing ones.
- Breaking V002's settings file or ribbon button.

## Constraints

- Must build on Linux with `dotnet build -p:EnableWindowsTargeting=true`.
- Revit API context rules: no Revit calls on the WPF thread.
- One `Ctrl+Z` undoes the whole run (single transaction group).
- Settings schema must read V002 files (version 3) and migrate them.

## Approaches Considered

### A. New V003 folder (chosen)

Clone V002 into `Menu/DetailLines/SectionRoofDetailLines_V003/`, add the new features
there. V002 stays untouched. The ribbon dropdown gains a third entry (V003 on top).

**Tradeoffs:** More files to maintain, but V002 users are unaffected. The standard
pattern for this project.

### B. Update V002 in place

Add everything into V002's existing code.

**Rejected:** The feature set is large (new element roles, text notes, filled regions).
Changing V002 risks breaking existing settings and behaviour. The project convention is
to create a new version folder for substantial additions.

### C. Separate tool

Create an entirely new tool for the linked-element lines and annotations.

**Rejected:** The core logic (cut profiles, section frames, line building) is the same.
A separate tool would duplicate all of it.

**Decision:** Approach A — the owner chose "New V003".

## Design

### 1. Element Roles

`ElementRole` gains two values:

```
StructuralColumn  — OST_StructuralColumns
StructuralFraming — OST_StructuralFraming
```

`VisibleElementCollector.RoleOf` maps them. The element tree shows them as tickable
categories alongside Roofs and Walls.

### 2. Per-Side Line Drawing for Walls/Columns/Framing

One shared set of checkboxes in the UI: **Top**, **Left**, **Right** (no Bottom — the
owner's request names top/left/right only).

These control which edges of the cut profile are drawn for walls, structural columns,
and structural framing — the same `ProfileSide` classification `CutProfileService`
already computes. `SectionLineBuilder` gets a new method `BuildStructuralCurves` that
works like `BuildRoofCurves` but reads the structural-side settings.

### 3. Adjacency Toggle

A new setting `StructuralLineMode`:

- **Independent** — draw lines on any ticked wall/column/framing element the section
  cuts, regardless of roofs.
- **AdjacentToRoof** — draw lines only when the element is within the adjacency
  tolerance of a ticked roof (current wall behaviour extended to columns and framing).

The toggle appears in the UI near the existing adjacency tolerance control.

### 4. Text Notes

Three input fields in the window: `TextNote1`, `TextNote2`, `TextNote3`. Each stores a
string in settings.

A new `TextNoteWriter` service:

- Takes the section view, the 3 strings, and the view's crop box.
- Picks a stacking position (e.g. top-left of the crop box, offset inward).
- Checks for existing `TextNote` elements nearby; nudges down/right if any overlap.
- Creates one `TextNote` per non-empty string, stacked vertically with a small gap.
- Uses the view's default `TextNoteType` (or the first available).

Empty strings are skipped — if all three are empty, nothing is placed.

### 5. Filled Regions (Hatches)

One `FilledRegionType` picker in the UI, choice saved in settings as the type's name.

A new `FilledRegionWriter` service:

- Takes the section view, the chosen `FilledRegionType`, and the crop box.
- Computes the centre of the crop box.
- Creates two 100×100 mm rectangles side by side (a small gap between them).
- Checks for existing `FilledRegion` or annotation elements at those positions; nudges
  if any overlap.
- Creates two `FilledRegion` instances using `FilledRegion.Create`.

If no `FilledRegionType` is selected or the project has none, this step is skipped.

### 6. Annotation Collision Avoidance

Both writers share a helper: given a target bounding box in view coordinates, collect
existing annotations (`FilteredElementCollector` by view, annotation categories), test
for overlap, and shift the target box in a chosen direction until clear or a max number
of nudges is reached.

### 7. Settings (schema version 4)

New fields on `SectionRoofLinesSettings`:

```csharp
bool DrawStructuralLines          // master toggle, default true
bool StructuralTop                // default true
bool StructuralLeft               // default true
bool StructuralRight              // default true
StructuralLineMode StructuralMode // default Independent
string TextNote1                  // default empty
string TextNote2                  // default empty
string TextNote3                  // default empty
string FilledRegionTypeName       // default empty (none selected)
bool PlaceTextNotes               // master toggle, default false
bool PlaceFilledRegions           // master toggle, default false
```

`Normalize()` migrates version 3 → 4 (new fields take their defaults; existing fields
carry over).

### 8. Run Flow

`SectionLineRunner.RunOneView` gains three new steps after the existing roof/wall logic:

1. Read and draw structural element profiles (columns, framing, and walls in the new
   mode) using the shared side settings.
2. Place text notes via `TextNoteWriter`.
3. Place filled regions via `FilledRegionWriter`.

All within the same transaction group → one Undo.

### 9. UI Changes

The window gets a new section below the existing wall controls:

- **Structural Lines** group: master toggle, top/left/right checkboxes, adjacency mode
  radio (independent / adjacent to roof), line style picker.
- **Annotations** group: 3 text input fields, filled region type picker, master toggles
  for text notes and filled regions.

### 10. Project Housekeeping

| Item | Detail |
|------|--------|
| Folder | `Menu/DetailLines/SectionRoofDetailLines_V003/` |
| Namespace | `Revit26_Plugin_Revised.SectionRoofDetailLines.V003` |
| ToolCatalog | `SectionRoofDetailLinesV003`, version `3.0.0` |
| Ribbon | V003 on top of the pulldown, V002 second, V001 third |
| Settings file | `settings_v003.json` in the same `SectionRoofDetailLines` folder |
| HTML preview | `Claude/Previews/SectionRoofDetailLines_V003_Window.html` |
| CHANGELOG | New entry under the next plugin version |

### What's Left to the Builder

- Exact pixel offsets for the annotation stacking and nudge logic.
- Text note type selection (default vs. picker) — start with the view's default.
- Whether the filled region gap is 5 mm or 10 mm — start with 5 mm, adjustable.
- The structural line style: share the existing wall line style picker, or add a third
  one — start by sharing the wall picker; a separate one can be added later if needed.
