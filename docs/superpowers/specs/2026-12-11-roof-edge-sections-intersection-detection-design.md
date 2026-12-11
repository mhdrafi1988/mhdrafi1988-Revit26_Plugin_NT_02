# Roof Edge Around Sections — Intersection Detection & Arc Chord

**Date:** 2026-12-11
**Tool:** RoofEdgeAroundSections V007 → bump to 7.4.0
**Plugin:** Revit26_Plugin_Revised

## Intent

When multiple roofs are selected, their planned edge sections can overlap in plan view. The user
needs to see which sections intersect so they can choose which to keep (1 or 2 from each group)
before creation. Additionally, curved/arc roof edges should use their straight-line chord for
section placement.

## Goals

1. Detect 2D (plan-view) bounding-box intersections between planned sections after plan build.
2. When the user clicks Run, if intersections exist, show a confirmation popup listing each
   intersection group with checkboxes — user picks which to keep.
3. Only the kept sections proceed to creation.
4. Arc/curve edges use the chord (line between endpoints) for section midpoint and inward normal.

## Non-goals

- Replacing the existing proximity merge (stays as-is, runs during plan build).
- Changing the section bounding box geometry itself.

## Approach (chosen)

### Intersection detection

- New `IntersectionDetectionService` in `Core/Services/`.
- For each Ready+Included row, compute the section's 2D footprint: 4 XY corners from the
  oriented bounding box (same geometry as `BuildSectionBoundingBox` in `SectionCreationService`).
- Use Separating Axis Theorem (SAT) for oriented-rectangle overlap in XY.
- Union-find to group transitive overlaps (A∩B, B∩C → one group {A,B,C}).
- Returns `List<IntersectionGroup>`, each with the overlapping `PlannedSection` rows.

### Intersection confirmation popup

- Same overlay pattern as the existing "Open created sections" popover.
- Shows groups with section name, roof, direction. Checkboxes to pick which to keep.
- "Continue" proceeds with only the kept rows; "Cancel" aborts Run.

### Arc chord handling

- In `RoofEdgeBucketingEngine.BucketEdges`, after selecting the best curve for a direction,
  if the curve is not a `Line`, derive an imaginary chord Line from endpoint 0 → endpoint 1.
- Use the chord's midpoint and tangent for `InwardNormal` computation.
- Store the chord as `EdgeCurve` on the `PlannedSection` row (the section is placed along
  the chord, not the arc).
- Log that the edge was curved and a chord was used.

### Flow

1. User clicks Run.
2. ViewModel runs `IntersectionDetectionService.FindGroups()` on included Ready rows.
3. If groups found → show intersection popup → user picks → proceed with kept rows.
4. If none → proceed as today.

## Alternatives considered

- **Auto-resolve intersections (keep the longer edge):** rejected — user wants explicit control.
- **Show intersections during plan build, not at Run time:** rejected — user wants the
  confirmation gate right before creation ("just confirm with user").

## What's left to the builder

- Exact popup layout (follow existing popover pattern).
- Union-find implementation details.
- PlannedSectionStatus: add `IntersectionRemoved` or reuse unchecking `IsIncluded`.
