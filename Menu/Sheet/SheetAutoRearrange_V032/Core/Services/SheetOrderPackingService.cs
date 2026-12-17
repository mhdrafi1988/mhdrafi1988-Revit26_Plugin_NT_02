using Autodesk.Revit.DB;
using Revit26_Plugin_Revised.SheetAutoRearrange.V032.Core.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Revit26_Plugin_Revised.SheetAutoRearrange.V032.Core.Services
{
    /// <summary>
    /// Sheet Auto Rearrange's only packing algorithm as of V009 (Reading
    /// Order still exists as a file for potential future use, but is no
    /// longer reachable from the UI — algorithm selection was removed per
    /// explicit request: "only on method is needed (by default)").
    ///
    /// V009 CHANGE: gap between views is now a single global H/V value
    /// (GapSettings.GlobalHorizontalGapMm / GlobalVerticalGapMm) instead of
    /// per-ViewType groups — ResolveGroup/ViewTypeGroupResolver removed
    /// entirely, every gap lookup below reads straight off GapSettings.
    ///
    /// V014 CHANGE: ShelfPackingService (Tall/Wide anchor + L-shape shelf
    /// system) REMOVED entirely, replaced by MasterRowBandPackingService —
    /// see that class's header for the full algorithm description and its
    /// known row-height plateau characteristic (ported as-specified,
    /// unfixed, per explicit request). There is no anchor concept anymore:
    /// every item goes through the same Master Row/Band pipeline, then any
    /// item that service could not place falls through to the simple
    /// row-packing tail below (GroupIntoRows), same as before.
    ///
    /// V014 FIX: overflow items (Fits=false) are now actually relocated
    /// below the titleblock's usable area (largeRect.Min.Y and downward)
    /// instead of keeping whatever in-bounds/overlapping coordinates the
    /// packer had already computed for them. Previously the Warning log
    /// message claimed "placed below the sheet" but nothing enforced that —
    /// an overflow item could sit anywhere the packer left it, including
    /// still inside the usable region overlapping another view. See the
    /// dedicated block near the end of Pack() for the relocation logic.
    ///
    /// V026 CHANGE: Pack() now splits `items` into ordered priority groups
    /// (BuildPriorityGroups) and packs each group in turn into its own
    /// shrinking sub-region via the new PackGroup helper (the pre-V026 body
    /// of Pack(), extracted unchanged) — see BuildPriorityGroups/PackGroup
    /// remarks. With priority grouping off (or no order configured), this
    /// is a single-group no-op: identical output to every version before
    /// V026.
    ///
    /// V031 CHANGE: BuildPriorityGroups is replaced by caller-built
    /// PackGroupSpec groups (user order + placement rule per group), and
    /// PackGroup gains a Keep-my-order mode — see Pack().
    /// </summary>
    public class SheetOrderPackingService
    {
        private const double MmToFeet = 1.0 / 304.8;

        private readonly MasterRowBandPackingService _masterRowPacker = new();

        // V022 NEW: the 4 non-banded strategies (MaxFill, RafisAlgo,
        // Skyline, SkylineWasteMap) — see FreeRectPackingService /
        // RafisAlgoPackingService for why RafisAlgo is a separate class.
        private readonly FreeRectPackingService _freeRectPacker = new();
        private readonly RafisAlgoPackingService _rafisAlgoPacker = new();

        /// <summary>
        /// V022 NEW: normalized shape all 3 packing services (MasterRowBand,
        /// FreeRect, RafisAlgo) are adapted into below, so the rest of
        /// Pack() — sheet-space conversion, row-tail fallback, overlap
        /// check, overflow relocation — reads one shape regardless of
        /// which of the 7 strategies ran.
        /// </summary>
        private readonly struct NormalizedPlacement
        {
            public readonly ViewOnSheetItem Item;
            public readonly double X, Y; // top-based intermediate space, same convention as all 3 services
            public NormalizedPlacement(ViewOnSheetItem item, double x, double y) { Item = item; X = x; Y = y; }
        }
        private sealed class NormalizedResult
        {
            public List<NormalizedPlacement> Placed { get; set; } = new();
            public List<ViewOnSheetItem> Unplaced { get; set; } = new();
            public double TotalHeightFeet { get; set; }
        }

        // ── Small shared conversions, used throughout Pack() — extracted
        // since "item.WidthMm/HeightMm * MmToFeet" was repeated inline at
        // every call site (6+ times) with no single source of truth.
        private static double WFeet(ViewOnSheetItem item) => item.WidthMm * MmToFeet;
        private static double HFeet(ViewOnSheetItem item) => item.HeightMm * MmToFeet;

        /// <summary>
        /// Axis-aligned left/right/top/bottom bounds of a placement's
        /// footprint, in sheet-space feet. Extracted from the overlap-check
        /// block below, where this exact 4-line "center + half-size ->
        /// bounds" computation was duplicated once for the candidate and
        /// once (inline, in a lambda) for each already-accepted item.
        /// </summary>
        private static (double left, double right, double top, double bottom) GetBounds(PackedViewPlacement p)
        {
            double halfW = WFeet(p.Item) / 2.0;
            double halfH = HFeet(p.Item) / 2.0;
            return (p.NewCenter.X - halfW, p.NewCenter.X + halfW, p.NewCenter.Y + halfH, p.NewCenter.Y - halfH);
        }

        /// <summary>
        /// Packs the ticked views into the usable area and returns one placement per view.
        ///
        /// V024: <paramref name="leftoverGroupMode"/>, <paramref name="columnToleranceMm"/> and
        /// <paramref name="withinColumnAlign"/> control the fallback layout for views the fill strategy left unplaced.
        ///
        /// V031 CHANGE: the V026 (enablePriorityGroups, priorityOrder) pair is replaced by
        /// <paramref name="groups"/> — the views already split into groups, in placement order, each with its
        /// views in the user's order and a <see cref="GroupPlacementRule"/>:
        ///  1. Strip groups (left / right) are packed first into full-height columns as wide as their widest view.
        ///  2. Corner groups are packed next into a block as wide as their widest view and pinned to their corner;
        ///     the rest of the area is cut to the larger rectangle beside the block (see OrderLayout.ReserveCorner).
        ///  3. The other groups fill what is left, top to bottom (NewRow), or beside the group before them (Continue).
        /// Sheet position (blockH/blockV) and Align &amp; Distribute act on step 3's views only, inside what is left.
        /// <paramref name="groups"/> null = one group of all views with NewRow, which is the V030 layout.
        /// <paramref name="orderMode"/> KeepMyOrder replaces the fill strategy with in-order rows (OrderLayout.PackInOrder).
        /// </summary>
        public List<PackedViewPlacement> Pack(
            List<ViewOnSheetItem> items,
            PlaceableRegion region,
            GapSettings gapSettings,
            double rowToleranceMm,
            RowAlignment rowAlignment,
            BlockAlignmentH blockH,
            BlockAlignmentV blockV,
            RowFillStrategy fillStrategy,
            LeftoverGroupMode leftoverGroupMode,
            double columnToleranceMm,
            BlockAlignmentH withinColumnAlign,
            IReadOnlyList<PackGroupSpec>? groups,
            ViewOrderMode orderMode,
            AlignDistributeSettings? alignDistribute = null,
            List<PackNote>? notes = null)
        {
            var results = new List<PackedViewPlacement>();
            if (items.Count == 0)
                return results;

            double toleranceFeet = rowToleranceMm * MmToFeet;
            double columnToleranceFeet = columnToleranceMm * MmToFeet;
            double hGapFeet = gapSettings.GlobalHorizontalGapMm * MmToFeet;
            double vGapFeet = gapSettings.GlobalVerticalGapMm * MmToFeet;

            var largeRect = region.LargeRect;
            double containerWidthFeet = largeRect.Width;

            var specs = NormalizeGroups(items, groups);

            List<PackedViewPlacement> PackInto(List<ViewOnSheetItem> groupItems, OrderLayout.Box box) =>
                PackGroup(groupItems, ToRegion(region, box), hGapFeet, vGapFeet, toleranceFeet, rowAlignment,
                    fillStrategy, leftoverGroupMode, columnToleranceFeet, withinColumnAlign, orderMode);

            // ── 1 + 2: reserved groups (strips, then corners) ──
            var main = new OrderLayout.Box(largeRect.Min.X, largeRect.Min.Y, largeRect.Max.X, largeRect.Max.Y);
            var reserved = new List<PackedViewPlacement>();

            foreach (var spec in specs.Where(s => s.Rule.IsStrip()))
            {
                double width = spec.Items.Max(WFeet);
                var (strip, rest) = OrderLayout.ReserveStrip(main, width, spec.Rule == GroupPlacementRule.RightStrip, hGapFeet);
                var placed = PackInto(spec.Items, strip);
                // Right strip: line the block up with the outer (right) edge.
                if (spec.Rule == GroupPlacementRule.RightStrip && placed.Count > 0)
                    Translate(placed, strip.MaxX - placed.Max(p => p.NewCenter.X + WFeet(p.Item) / 2.0), 0);
                reserved.AddRange(placed);
                main = rest;
                notes?.Add(new PackNote(false, $"{spec.Name}: {(spec.Rule == GroupPlacementRule.RightStrip ? "right" : "left")} strip, {strip.Width / MmToFeet:0} mm wide."));
            }

            foreach (var spec in specs.Where(s => s.Rule.IsCorner()))
            {
                double width = Math.Min(spec.Items.Max(WFeet), main.Width);
                var placed = PackInto(spec.Items, new OrderLayout.Box(main.MinX, main.MinY, main.MinX + width, main.MaxY));
                if (placed.Count == 0)
                    continue;
                double bMinX = placed.Min(p => p.NewCenter.X - WFeet(p.Item) / 2.0);
                double bMaxX = placed.Max(p => p.NewCenter.X + WFeet(p.Item) / 2.0);
                double bMinY = placed.Min(p => p.NewCenter.Y - HFeet(p.Item) / 2.0);
                double bMaxY = placed.Max(p => p.NewCenter.Y + HFeet(p.Item) / 2.0);
                var (block, rest) = OrderLayout.ReserveCorner(main, bMaxX - bMinX, bMaxY - bMinY, spec.Rule, hGapFeet, vGapFeet);
                Translate(placed, block.MinX - bMinX, block.MaxY - bMaxY);
                reserved.AddRange(placed);
                main = rest;
                notes?.Add(new PackNote(false, $"{spec.Name}: pinned {CornerText(spec.Rule)}."));
            }

            // ── 3: flowing groups, inside what is left ──
            var flowSpecs = specs.Where(s => !s.Rule.IsReserved()).ToList();

            // Ordered modes: items go in a fixed order (user's, bubble number, or reading order).
            // A Continue group carries on the row flow of the group before it.
            if (orderMode == ViewOrderMode.KeepMyOrder || orderMode == ViewOrderMode.BubbleNumber || orderMode == ViewOrderMode.ReadingOrder)
            {
                var merged = new List<PackGroupSpec>();
                foreach (var s in flowSpecs)
                {
                    if (s.Rule == GroupPlacementRule.Continue && merged.Count > 0)
                        merged[merged.Count - 1] = new PackGroupSpec(merged[merged.Count - 1].Name + " + " + s.Name,
                            merged[merged.Count - 1].Items.Concat(s.Items).ToList(), GroupPlacementRule.NewRow);
                    else
                        merged.Add(s);
                }
                flowSpecs = merged;
            }

            var flat = new List<PackedViewPlacement>();
            double cursorTopY = main.MaxY;
            // The current band: its top, and how far right the groups in it reach.
            double bandTopY = main.MaxY, bandRightX = main.MinX;
            bool haveBand = false;

            foreach (var spec in flowSpecs)
            {
                List<PackedViewPlacement>? groupPlacements = null;

                // Best fit + Continue: try the space to the right of the band; keep it only when every view fits there.
                if (spec.Rule == GroupPlacementRule.Continue && haveBand && bandRightX + hGapFeet < main.MaxX)
                {
                    var side = new OrderLayout.Box(bandRightX + hGapFeet, main.MinY, main.MaxX, bandTopY);
                    var trial = PackInto(spec.Items, side);
                    bool allInside = trial.Count == spec.Items.Count && trial.All(p =>
                        p.NewCenter.X - WFeet(p.Item) / 2.0 >= side.MinX - 1e-6 &&
                        p.NewCenter.X + WFeet(p.Item) / 2.0 <= side.MaxX + 1e-6 &&
                        p.NewCenter.Y - HFeet(p.Item) / 2.0 >= side.MinY - 1e-6 &&
                        p.NewCenter.Y + HFeet(p.Item) / 2.0 <= side.MaxY + 1e-6);
                    if (allInside)
                    {
                        groupPlacements = trial;
                        bandRightX = trial.Max(p => p.NewCenter.X + WFeet(p.Item) / 2.0);
                    }
                    else
                    {
                        notes?.Add(new PackNote(false, $"{spec.Name}: no room beside the group before it — started a new row."));
                    }
                }

                if (groupPlacements == null)
                {
                    groupPlacements = PackInto(spec.Items, new OrderLayout.Box(main.MinX, main.MinY, main.MaxX, cursorTopY));
                    if (groupPlacements.Count == 0)
                        continue;
                    bandTopY = cursorTopY;
                    bandRightX = groupPlacements.Max(p => p.NewCenter.X + WFeet(p.Item) / 2.0);
                    haveBand = true;
                }

                flat.AddRange(groupPlacements);

                // Next new row starts below everything placed so far.
                cursorTopY = Math.Min(cursorTopY,
                    groupPlacements.Min(p => p.NewCenter.Y - HFeet(p.Item) / 2.0) - vGapFeet);
            }

            if (flat.Count == 0 && reserved.Count == 0)
                return results;

            // Step 4: sheet position (whole-block alignment) of the flowing views, inside what is left.
            if (flat.Count > 0)
            {
                double blockMinX = flat.Min(p => p.NewCenter.X - WFeet(p.Item) / 2.0);
                double blockMaxX = flat.Max(p => p.NewCenter.X + WFeet(p.Item) / 2.0);
                double blockMinY = flat.Min(p => p.NewCenter.Y - HFeet(p.Item) / 2.0);
                double blockMaxY = flat.Max(p => p.NewCenter.Y + HFeet(p.Item) / 2.0);
                double blockWidth = blockMaxX - blockMinX;
                double blockHeight = blockMaxY - blockMinY;

                double shiftX = blockH switch
                {
                    BlockAlignmentH.Left => main.MinX - blockMinX,
                    BlockAlignmentH.Right => main.MaxX - blockMaxX,
                    _ => (main.MinX + main.Width / 2.0) - (blockMinX + blockWidth / 2.0)
                };
                double shiftY = blockV switch
                {
                    BlockAlignmentV.Top => main.MaxY - blockMaxY,
                    BlockAlignmentV.Bottom => main.MinY - blockMinY,
                    _ => (main.MinY + main.Height / 2.0) - (blockMinY + blockHeight / 2.0)
                };
                double shiftedTopY = blockMaxY + shiftY;
                if (shiftedTopY > main.MaxY)
                    shiftY -= (shiftedTopY - main.MaxY);
                // A block wider than what is left keeps its left edge in place rather than sliding into a strip.
                if (blockWidth > main.Width + 1e-6)
                    shiftX = main.MinX - blockMinX;

                Translate(flat, shiftX, shiftY);
            }

            // Reserved views come first: when two views overlap, the first one keeps its place.
            foreach (var placement in reserved.Concat(flat))
            {
                var shifted = placement.NewCenter;

                double halfW = WFeet(placement.Item) / 2.0;
                double halfH = HFeet(placement.Item) / 2.0;

                double itemBandTop = shifted.Y + halfH;
                double itemBandBottom = shifted.Y - halfH;
                var (fitMinX, fitMaxX, fitRect) = region.GetUsableXRangeAtY(itemBandTop, itemBandBottom);

                bool fits = (shifted.X - halfW) >= fitMinX - 1e-6
                            && (shifted.X + halfW) <= fitMaxX + 1e-6
                            && (shifted.Y - halfH) >= fitRect.Min.Y - 1e-6
                            && (shifted.Y + halfH) <= fitRect.Max.Y + 1e-6;

                results.Add(new PackedViewPlacement
                {
                    Item = placement.Item,
                    NewCenter = shifted,
                    Fits = fits
                });
            }

            // ── V013 NEW: pairwise overlap detection ────────────────────
            // The region fit-check above only verifies each view's box sits
            // within the sheet's usable area — it never checked whether two
            // views' boxes overlap EACH OTHER. This is the actual bug
            // behind views showing up on top of one another with "0
            // overflow" reported: every view could individually be inside
            // the usable region while still colliding with a neighbor.
            //
            // Resolution order (flagged, confirmed): the FIRST view in
            // `results` order (i.e. the row-packing/shelf placement
            // sequence already computed above) that occupies a given spot
            // wins and keeps Fits=true; any LATER view whose box overlaps
            // an already-accepted box gets Fits=false. This is O(n^2) —
            // fine for realistic per-sheet view counts (tens, not
            // thousands) — checked only among views that already passed
            // the region fit-check, since a view already flagged Overflow
            // for being outside the region doesn't need an overlap check.
            var accepted = new List<PackedViewPlacement>();
            foreach (var candidate in results)
            {
                if (!candidate.Fits)
                    continue; // already failed the region check — leave as Overflow, don't bother checking overlap

                var (left, right, top, bottom) = GetBounds(candidate);

                bool overlapsAccepted = accepted.Any(a =>
                {
                    var (aLeft, aRight, aTop, aBottom) = GetBounds(a);

                    // Standard axis-aligned rectangle overlap test: two
                    // rects DON'T overlap if one is entirely to the left,
                    // right, above, or below the other. A tiny tolerance
                    // (1e-6 ft ≈ 0.0003mm) avoids flagging boxes that are
                    // merely touching edge-to-edge (e.g. zero-gap packing)
                    // as a false-positive overlap.
                    bool separated = right <= aLeft + 1e-6
                                      || left >= aRight - 1e-6
                                      || bottom >= aTop - 1e-6
                                      || top <= aBottom + 1e-6;
                    return !separated;
                });

                if (overlapsAccepted)
                {
                    candidate.Fits = false;
                }
                else
                {
                    accepted.Add(candidate);
                }
            }

            // NOTE: V014 — the shelf-overflow-grouping block that used to
            // run here (dragging a Tall/Wide anchor's shelved items into
            // Overflow together when the anchor itself didn't fit) has been
            // REMOVED along with the anchor system. Every item's Fits value
            // now comes purely from the region-fit + overlap checks above —
            // there's no "block" concept left to group failures by.

            // ── V014 NEW: actually relocate overflow items below the
            // titleblock's usable area. Previously, an item marked
            // Fits=false simply kept whatever NewCenter the packer had
            // already computed for it (usually still WITHIN the usable
            // region's bounds, or overlapping another view) — the log
            // message claimed "placed below the sheet" but nothing moved
            // it there. This repacks every overflow item into simple rows
            // starting at the region's bottom edge (largeRect.Min.Y) and
            // growing further downward, left-to-right, using the same
            // gap values as everywhere else. This area is intentionally
            // unbounded (nothing below the titleblock constrains it), so
            // these items stay Fits=false (still Overflow — they didn't
            // fit ON the sheet) but now sit at real, non-overlapping
            // coordinates a user can actually find and deal with.
            var overflowItems = results.Where(r => !r.Fits).Select(r => r.Item).ToList();
            if (overflowItems.Count > 0)
            {
                double overflowCursorY = largeRect.Min.Y - vGapFeet;

                // Pack tallest-first per row, matching this file's general
                // convention elsewhere (row height = tallest item in the
                // row); simple left-to-right fill, wrapping to a new row
                // once the row would exceed the titleblock's own width so
                // the overflow group stays visually aligned under it.
                var sortedOverflow = overflowItems.OrderByDescending(i => i.HeightMm).ToList();
                var overflowRows = new List<List<ViewOnSheetItem>>();
                var currentOverflowRow = new List<ViewOnSheetItem>();
                double currentRowWidthFeet = 0.0;

                foreach (var item in sortedOverflow)
                {
                    double wFeet = WFeet(item);
                    double advance = currentOverflowRow.Count > 0 ? wFeet + hGapFeet : wFeet;

                    if (currentOverflowRow.Count > 0 && currentRowWidthFeet + advance > containerWidthFeet + 1e-6)
                    {
                        overflowRows.Add(currentOverflowRow);
                        currentOverflowRow = new List<ViewOnSheetItem>();
                        currentRowWidthFeet = 0.0;
                        advance = wFeet;
                    }

                    currentOverflowRow.Add(item);
                    currentRowWidthFeet += advance;
                }
                if (currentOverflowRow.Count > 0)
                    overflowRows.Add(currentOverflowRow);

                foreach (var row in overflowRows)
                {
                    double rowHeightFeet = row.Max(i => i.HeightMm) * MmToFeet;
                    double rowTopY = overflowCursorY;
                    double rowBottomY = rowTopY - rowHeightFeet;
                    double cursorX = largeRect.Min.X;

                    foreach (var item in row)
                    {
                        double wFeet = WFeet(item);
                        double hFeet = HFeet(item);

                        // Bottom-aligned within its overflow row, matching
                        // this service's general bottom-alignment
                        // convention (RowAlignment default, MasterRowBand
                        // strategies) — keeps shorter overflow items flush
                        // with taller neighbors instead of floating.
                        double itemBottom = rowBottomY;
                        double itemTop = itemBottom + hFeet;
                        var center = new XYZ(cursorX + wFeet / 2.0, (itemTop + itemBottom) / 2.0, 0);

                        var existing = results.First(r => r.Item.ViewportId == item.ViewportId);
                        existing.NewCenter = center;
                        // existing.Fits stays false — this is still Overflow,
                        // just relocated to a real, findable spot below the sheet.

                        cursorX += wFeet + hGapFeet;
                    }

                    overflowCursorY = rowBottomY - vGapFeet;
                }
            }

            // V029 NEW: Align & Distribute — rebuilds the views that fit as aligned
            // rows / columns / a table inside the usable area. Off (the default)
            // skips this, so the result above is returned exactly as in V028.
            // V031: only the flowing views, inside what the strips and corners left.
            if (alignDistribute != null && alignDistribute.IsActive)
            {
                var flowItems = new HashSet<ElementId>(flat.Select(p => p.Item.ViewportId));
                var mainRect = new RectFeet(new XYZ(main.MinX, main.MinY, 0), new XYZ(main.MaxX, main.MaxY, 0));
                ApplyAlignDistribute(results.Where(r => flowItems.Contains(r.Item.ViewportId)).ToList(),
                    mainRect, alignDistribute, hGapFeet, vGapFeet,
                    toleranceFeet, columnToleranceFeet, blockH, blockV, notes);
            }

            return results;
        }

        private static void Translate(List<PackedViewPlacement> placements, double dx, double dy)
        {
            foreach (var p in placements)
                p.NewCenter = new XYZ(p.NewCenter.X + dx, p.NewCenter.Y + dy, 0);
        }

        private static PlaceableRegion ToRegion(PlaceableRegion template, OrderLayout.Box box) =>
            new(template.Mode, new RectFeet(new XYZ(box.MinX, box.MinY, 0), new XYZ(box.MaxX, box.MaxY, 0)), template.DisplayText);

        private static string CornerText(GroupPlacementRule rule) => rule switch
        {
            GroupPlacementRule.TopLeft => "top left",
            GroupPlacementRule.TopRight => "top right",
            GroupPlacementRule.BottomLeft => "bottom left",
            _ => "bottom right"
        };

        /// <summary>
        /// V031 NEW (replaces V026's BuildPriorityGroups): keeps only the given items, drops empty groups, and
        /// adds any item no group lists as a last NewRow group, so every item is placed exactly once.
        /// Null or empty <paramref name="groups"/> = one NewRow group of all items in their given order.
        /// </summary>
        private static List<PackGroupSpec> NormalizeGroups(List<ViewOnSheetItem> items, IReadOnlyList<PackGroupSpec>? groups)
        {
            var result = new List<PackGroupSpec>();
            if (groups == null || groups.Count == 0)
            {
                result.Add(new PackGroupSpec("All views", items, GroupPlacementRule.NewRow));
                return result;
            }

            var wanted = new HashSet<ElementId>(items.Select(i => i.ViewportId));
            var claimed = new HashSet<ElementId>();
            foreach (var g in groups)
            {
                var list = g.Items.Where(i => wanted.Contains(i.ViewportId) && claimed.Add(i.ViewportId)).ToList();
                if (list.Count > 0)
                    result.Add(new PackGroupSpec(g.Name, list, g.Rule));
            }

            var rest = items.Where(i => !claimed.Contains(i.ViewportId)).ToList();
            if (rest.Count > 0)
                result.Add(new PackGroupSpec("Other views", rest, GroupPlacementRule.NewRow));
            return result;
        }

        /// <summary>
        /// V029 NEW: moves the views that fit onto shared row / column lines and spreads
        /// them across the usable area (see <see cref="AlignDistributeLayout"/>). Overflow
        /// views keep their place below the sheet. When the aligned layout does not fit,
        /// or would overlap, nothing is moved and a warning note is added — the packed
        /// layout is kept (owner's choice: fall back and warn, never push a view to overflow).
        /// </summary>
        private static void ApplyAlignDistribute(
            List<PackedViewPlacement> results, RectFeet area, AlignDistributeSettings settings,
            double hGapFeet, double vGapFeet, double rowToleranceFeet, double columnToleranceFeet,
            BlockAlignmentH blockH, BlockAlignmentV blockV, List<PackNote>? notes)
        {
            var fitting = results.Where(r => r.Fits).ToList();
            if (fitting.Count == 0)
                return;

            var boxes = fitting
                .Select((p, i) => new LayoutBox(i, p.NewCenter.X, p.NewCenter.Y, WFeet(p.Item), HFeet(p.Item)))
                .ToList();

            var layout = AlignDistributeLayout.Arrange(boxes,
                area.Min.X, area.Min.Y, area.Max.X, area.Max.Y, settings,
                hGapFeet, vGapFeet, rowToleranceFeet, columnToleranceFeet, blockH, blockV);

            if (!layout.Applied)
            {
                string side = layout.FailReason == AlignFailReason.WidthExceeded ? "width" : "height";
                notes?.Add(new PackNote(true,
                    $"Align & Distribute skipped — the aligned layout needs {layout.Needed / MmToFeet:0} mm of {side}, " +
                    $"the usable area has {layout.Available / MmToFeet:0} mm. Normal packing kept."));
                return;
            }

            // Last check before anything moves: every view inside the area, no two overlapping.
            var moved = boxes.Select(b => (b, c: layout.Centers[b.Key])).ToList();
            bool safe = moved.All(m =>
                m.c.X - m.b.Width / 2.0 >= area.Min.X - 1e-6 && m.c.X + m.b.Width / 2.0 <= area.Max.X + 1e-6 &&
                m.c.Y - m.b.Height / 2.0 >= area.Min.Y - 1e-6 && m.c.Y + m.b.Height / 2.0 <= area.Max.Y + 1e-6);
            for (int i = 0; safe && i < moved.Count; i++)
            {
                for (int j = i + 1; j < moved.Count; j++)
                {
                    bool apart = Math.Abs(moved[i].c.X - moved[j].c.X) >= (moved[i].b.Width + moved[j].b.Width) / 2.0 - 1e-6
                              || Math.Abs(moved[i].c.Y - moved[j].c.Y) >= (moved[i].b.Height + moved[j].b.Height) / 2.0 - 1e-6;
                    if (!apart)
                    {
                        safe = false;
                        break;
                    }
                }
            }

            if (!safe)
            {
                notes?.Add(new PackNote(true, "Align & Distribute skipped — the aligned layout would overlap or leave the usable area. Normal packing kept."));
                return;
            }

            foreach (var (b, c) in moved)
                fitting[b.Key].NewCenter = new XYZ(c.X, c.Y, 0);

            notes?.Add(new PackNote(false,
                $"Align & Distribute applied — {layout.Rows} row(s) × {layout.Columns} column(s), {fitting.Count} view(s)."));
        }

        /// <summary>
        /// V026 NEW (V031: plus <c>orderMode</c>): runs the main fill strategy + leftover fallback for ONE
        /// group against ITS OWN region (a full-width slice of the
        /// sheet's usable area, starting at that group's own top edge — see
        /// the Pack() loop that builds groupRegion per group). This is
        /// exactly the pre-V026 body of Pack() from the fill-strategy switch
        /// through the leftover layout, extracted unchanged so a single
        /// no-priority-grouping call (Pack()'s groups == [items] case) stays
        /// byte-identical to every version before V026. Returns every
        /// group item's placement — some may still land past `region`'s own
        /// bottom edge (that's fine; the FINAL region-fit check in Pack()
        /// uses the outer, full-sheet region, not this group's slice).
        /// </summary>
        private List<PackedViewPlacement> PackGroup(
            List<ViewOnSheetItem> items,
            PlaceableRegion region,
            double hGapFeet,
            double vGapFeet,
            double toleranceFeet,
            RowAlignment rowAlignment,
            RowFillStrategy fillStrategy,
            LeftoverGroupMode leftoverGroupMode,
            double columnToleranceFeet,
            BlockAlignmentH withinColumnAlign,
            ViewOrderMode orderMode)
        {
            var largeRect = region.LargeRect;
            double containerWidthFeet = largeRect.Width;
            double containerHeightMaxFeet = largeRect.Height;

            // V031 NEW: ordered modes — views go in a fixed order, left to right, wrapping to new rows.
            // Every view is placed; any past the bottom is flagged and moved below the sheet by Pack().
            if (orderMode == ViewOrderMode.KeepMyOrder || orderMode == ViewOrderMode.BubbleNumber || orderMode == ViewOrderMode.ReadingOrder)
            {
                var slots = OrderLayout.PackInOrder(items.Select(i => (WFeet(i), HFeet(i))).ToList(),
                    containerWidthFeet, hGapFeet, vGapFeet, rowAlignment, out _);
                return slots.Select(sl => new PackedViewPlacement
                {
                    Item = items[sl.Index],
                    NewCenter = new XYZ(largeRect.Min.X + sl.X + WFeet(items[sl.Index]) / 2.0,
                        largeRect.Max.Y - sl.Y - HFeet(items[sl.Index]) / 2.0, 0),
                    Fits = true
                }).ToList();
            }

            // V014: MasterRowBandPackingService's single `gap` parameter uses
            // the Horizontal global gap for both axes, per explicit request
            // ("keep separate H/V gap fields, just feed the same value to
            // both internally") — the spec itself only supports one uniform
            // gap value, so H is the chosen source of truth here.
            //
            // V022 NEW: MaxFill/Skyline/SkylineWasteMap and RafisAlgo run
            // through separate services (see class remarks) but are
            // normalized into the same shape below — FreeRectPackingService
            // and RafisAlgoPackingService both take H and V gap separately
            // (unlike MasterRowBandPackingService's single uniform `gap`),
            // since neither one's spec has that one-gap limitation.
            var masterResult = new NormalizedResult();
            switch (fillStrategy)
            {
                case RowFillStrategy.Shelf:
                case RowFillStrategy.Guillotine:
                case RowFillStrategy.MaxRects:
                    {
                        var r = _masterRowPacker.Pack(items, containerWidthFeet, containerHeightMaxFeet, hGapFeet, fillStrategy);
                        masterResult.Placed = r.Placed.Select(p => new NormalizedPlacement(p.Item, p.X, p.Y)).ToList();
                        masterResult.Unplaced = r.Unplaced;
                        masterResult.TotalHeightFeet = r.TotalHeightFeet;
                        break;
                    }
                case RowFillStrategy.MaxFill:
                case RowFillStrategy.Skyline:
                case RowFillStrategy.SkylineWasteMap:
                    {
                        var r = _freeRectPacker.Pack(items, containerWidthFeet, containerHeightMaxFeet, hGapFeet, vGapFeet, fillStrategy);
                        masterResult.Placed = r.Placed.Select(p => new NormalizedPlacement(p.Item, p.X, p.Y)).ToList();
                        masterResult.Unplaced = r.Unplaced;
                        masterResult.TotalHeightFeet = r.TotalHeightFeet;
                        break;
                    }
                case RowFillStrategy.RafisAlgo:
                    {
                        var r = _rafisAlgoPacker.Pack(items, containerWidthFeet, containerHeightMaxFeet, hGapFeet, vGapFeet);
                        masterResult.Placed = r.Placed.Select(p => new NormalizedPlacement(p.Item, p.X, p.Y)).ToList();
                        masterResult.Unplaced = r.Unplaced;
                        masterResult.TotalHeightFeet = r.TotalHeightFeet;
                        break;
                    }
                default:
                    throw new ArgumentOutOfRangeException(nameof(fillStrategy));
            }

            // Convert the service's top-based (row 0 at Y=0, growing down)
            // intermediate space into sheet-space centers. Row-space Y=0
            // maps to this group's region top edge (largeRect.Max.Y); Y
            // grows downward in row-space, so sheet Y = largeRect.Max.Y - rowY.
            var masterPlacements = new List<PackedViewPlacement>();
            foreach (var p in masterResult.Placed)
            {
                double wFeet = WFeet(p.Item);
                double hFeet = HFeet(p.Item);

                double sheetTopY = largeRect.Max.Y - p.Y;
                double sheetBottomY = sheetTopY - hFeet;
                double centerY = (sheetTopY + sheetBottomY) / 2.0;

                double sheetLeftX = largeRect.Min.X + p.X;
                double centerX = sheetLeftX + wFeet / 2.0;

                masterPlacements.Add(new PackedViewPlacement
                {
                    Item = p.Item,
                    NewCenter = new XYZ(centerX, centerY, 0),
                    Fits = true
                });
            }

            var remainingItems = masterResult.Unplaced;

            var laidOutBands = leftoverGroupMode == LeftoverGroupMode.Column
                ? LayOutLeftoversByColumn(remainingItems, region, largeRect, masterPlacements,
                    columnToleranceFeet, withinColumnAlign, hGapFeet, vGapFeet)
                : LayOutLeftoversByRow(remainingItems, region, largeRect, masterResult,
                    toleranceFeet, rowAlignment, hGapFeet, vGapFeet);

            return masterPlacements.Concat(laidOutBands.SelectMany(r => r)).ToList();
        }


        /// <summary>
        /// The original (pre-V024) leftover-item fallback: groups
        /// unplaced items into horizontal bands by Y-proximity (Row
        /// Tolerance), each band filled right-to-left, with shorter items
        /// aligned per rowAlignment against the band's tallest item. Bands
        /// start right below wherever the main fill strategy's block ended
        /// (or the region's top edge, if it placed nothing).
        /// </summary>
        private List<List<PackedViewPlacement>> LayOutLeftoversByRow(
            List<ViewOnSheetItem> remainingItems,
            PlaceableRegion region,
            RectFeet largeRect,
            NormalizedResult masterResult,
            double toleranceFeet,
            RowAlignment rowAlignment,
            double hGapFeet,
            double vGapFeet)
        {
            var rows = GroupIntoRows(remainingItems, toleranceFeet);
            foreach (var row in rows)
                row.Sort((a, b) => b.CurrentCenter.X.CompareTo(a.CurrentCenter.X));

            var laidOutRows = new List<List<PackedViewPlacement>>();
            double cursorY = masterResult.Placed.Count > 0
                ? (largeRect.Max.Y - masterResult.TotalHeightFeet)
                : region.GetOverallBounds().Max.Y;

            foreach (var row in rows)
            {
                double rowHeightFeet = row.Max(i => i.HeightMm) * MmToFeet;
                double bandTop = cursorY;
                double bandBottom = cursorY - rowHeightFeet;

                var (rangeMinX, rangeMaxX, usedRect) = region.GetUsableXRangeAtY(bandTop, bandBottom);
                double cursorX = rangeMaxX;

                var rowResults = new List<PackedViewPlacement>();

                foreach (var item in row)
                {
                    double wFeet = WFeet(item);
                    double hFeet = HFeet(item);

                    double right = cursorX;
                    double left = right - wFeet;

                    double top = rowAlignment switch
                    {
                        RowAlignment.Top => cursorY,
                        RowAlignment.Bottom => cursorY - (rowHeightFeet - hFeet),
                        _ => cursorY - (rowHeightFeet - hFeet) / 2.0
                    };
                    double bottom = top - hFeet;

                    var center = new XYZ((left + right) / 2.0, (top + bottom) / 2.0, 0);

                    rowResults.Add(new PackedViewPlacement { Item = item, NewCenter = center, Fits = true });

                    cursorX = left - hGapFeet;
                }

                laidOutRows.Add(rowResults);

                cursorY -= rowHeightFeet + vGapFeet;
            }

            return laidOutRows;
        }

        /// <summary>
        /// V024 NEW: the column-mode mirror of LayOutLeftoversByRow — groups
        /// unplaced items into vertical bands by X-proximity (Column
        /// Tolerance), each band filled top-to-bottom, with narrower items
        /// aligned per withinColumnAlign against the band's widest item.
        /// Bands start immediately right of the main fill strategy's placed
        /// block (its rightmost occupied edge — the main strategy has no
        /// single "total width" the way it has TotalHeightFeet, since it's a
        /// row/band packer that grows downward, so the widest placed item's
        /// right edge is used as the safe starting point instead), or the
        /// region's left edge if it placed nothing. Each band spans the
        /// region's full usable height, top to bottom — mirroring how a row
        /// band spans the region's full usable width regardless of what the
        /// main strategy actually used.
        /// </summary>
        private List<List<PackedViewPlacement>> LayOutLeftoversByColumn(
            List<ViewOnSheetItem> remainingItems,
            PlaceableRegion region,
            RectFeet largeRect,
            List<PackedViewPlacement> masterPlacements,
            double toleranceFeet,
            BlockAlignmentH withinColumnAlign,
            double hGapFeet,
            double vGapFeet)
        {
            var columns = GroupIntoColumns(remainingItems, toleranceFeet);
            foreach (var column in columns)
                column.Sort((a, b) => b.CurrentCenter.Y.CompareTo(a.CurrentCenter.Y));

            var laidOutColumns = new List<List<PackedViewPlacement>>();
            double cursorX = masterPlacements.Count > 0
                ? masterPlacements.Max(p => p.NewCenter.X + WFeet(p.Item) / 2.0) + hGapFeet
                : region.GetOverallBounds().Min.X;

            var overallBounds = region.GetOverallBounds();

            foreach (var column in columns)
            {
                double columnWidthFeet = column.Max(i => i.WidthMm) * MmToFeet;
                double bandLeft = cursorX;
                double bandRight = cursorX + columnWidthFeet;

                double rangeMaxY = overallBounds.Max.Y;
                double cursorY = rangeMaxY;

                var columnResults = new List<PackedViewPlacement>();

                foreach (var item in column)
                {
                    double wFeet = WFeet(item);
                    double hFeet = HFeet(item);

                    double top = cursorY;
                    double bottom = top - hFeet;

                    double left = withinColumnAlign switch
                    {
                        BlockAlignmentH.Left => bandLeft,
                        BlockAlignmentH.Right => bandRight - wFeet,
                        _ => bandLeft + (columnWidthFeet - wFeet) / 2.0
                    };
                    double right = left + wFeet;

                    var center = new XYZ((left + right) / 2.0, (top + bottom) / 2.0, 0);

                    columnResults.Add(new PackedViewPlacement { Item = item, NewCenter = center, Fits = true });

                    cursorY = bottom - vGapFeet;
                }

                laidOutColumns.Add(columnResults);

                cursorX = bandRight + hGapFeet;
            }

            return laidOutColumns;
        }

        private List<List<ViewOnSheetItem>> GroupIntoRows(List<ViewOnSheetItem> items, double toleranceFeet)
        {
            if (items.Count == 0)
                return new List<List<ViewOnSheetItem>>();

            var sorted = items.OrderByDescending(i => i.CurrentCenter.Y).ToList();

            var rows = new List<List<ViewOnSheetItem>>();
            var currentRow = new List<ViewOnSheetItem>();
            double? currentRowY = null;

            foreach (var item in sorted)
            {
                if (currentRowY == null || Math.Abs(item.CurrentCenter.Y - currentRowY.Value) <= toleranceFeet)
                {
                    currentRow.Add(item);
                    currentRowY ??= item.CurrentCenter.Y;
                }
                else
                {
                    rows.Add(currentRow);
                    currentRow = new List<ViewOnSheetItem> { item };
                    currentRowY = item.CurrentCenter.Y;
                }
            }

            if (currentRow.Count > 0)
                rows.Add(currentRow);

            return rows;
        }

        /// <summary>V024 NEW: the column-mode mirror of GroupIntoRows — groups by X-proximity instead of Y.</summary>
        private List<List<ViewOnSheetItem>> GroupIntoColumns(List<ViewOnSheetItem> items, double toleranceFeet)
        {
            if (items.Count == 0)
                return new List<List<ViewOnSheetItem>>();

            var sorted = items.OrderBy(i => i.CurrentCenter.X).ToList();

            var columns = new List<List<ViewOnSheetItem>>();
            var currentColumn = new List<ViewOnSheetItem>();
            double? currentColumnX = null;

            foreach (var item in sorted)
            {
                if (currentColumnX == null || Math.Abs(item.CurrentCenter.X - currentColumnX.Value) <= toleranceFeet)
                {
                    currentColumn.Add(item);
                    currentColumnX ??= item.CurrentCenter.X;
                }
                else
                {
                    columns.Add(currentColumn);
                    currentColumn = new List<ViewOnSheetItem> { item };
                    currentColumnX = item.CurrentCenter.X;
                }
            }

            if (currentColumn.Count > 0)
                columns.Add(currentColumn);

            return columns;
        }
    }
}
