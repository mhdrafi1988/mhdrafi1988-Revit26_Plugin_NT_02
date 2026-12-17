using Revit26_Plugin_Revised.Shared.Services;
using Autodesk.Revit.DB;
using Revit26_Plugin_Revised.SheetAutoRearrange.V032.Core.Models;
using Revit26_Plugin_Revised.SheetAutoRearrange.V032.Core.Services;
using Revit26_Plugin_Revised.Shared.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace Revit26_Plugin_Revised.SheetAutoRearrange.V032.Core.Engine
{
    /// <summary>
    /// Orchestrates a full Run: deletes unticked viewports, packs ticked
    /// viewports, and moves each viewport to its new center. One Transaction
    /// per Run (per suite convention — no transaction-in-loop). Rolls back
    /// entirely on failure.
    ///
    /// V009 CHANGE: algorithm selection removed from the UI — Sheet Order is
    /// now the only algorithm, called directly (no more switch/dispatch on
    /// a RearrangeAlgorithm parameter).
    ///
    /// V021 CLEANUP: RearrangeAlgorithm enum and ReadingOrderPackingService
    /// (confirmed unused since V009, per the note above) deleted outright.
    ///
    /// V009 CHANGE: with the Placeable Area UI (including manual override)
    /// removed, a null region at Run time can ONLY mean "no title block
    /// found, or its geometry could not be read" — the caller
    /// (SheetAutoRearrangeEventHandler.ExecuteRun) already checks
    /// MultipleTitleBlocksFound separately BEFORE calling Run, so that case
    /// never reaches here. Message updated accordingly.
    ///
    /// V026 CHANGE: Run() gains enablePriorityGroups/priorityOrder, forwarded
    /// straight through to SheetOrderPackingService.Pack() — see that
    /// class's BuildPriorityGroups/PackGroup remarks for the actual grouping
    /// logic. Off by default, so an existing caller passing false/empty gets
    /// identical behavior to every version before V026.
    ///
    /// V029 CHANGE: Run() gains alignDistribute (Align &amp; Distribute options), forwarded
    /// to SheetOrderPackingService.Pack(); its notes (applied / skipped) go to the log.
    /// Null or all Off = the V028 result.
    ///
    /// V032 CHANGE: Run() gains viewTitles. Before packing it tidies the titles of the ticked
    /// views (line length, standard position; see ViewTitleService), measures them again, and
    /// packs footprints (box + title) when asked. Each packed footprint centre is turned back
    /// into a box centre before the move. Null or all off = the V030 result.
    /// </summary>
    public class RearrangeEngine
    {
        private readonly SheetOrderPackingService _sheetOrderService = new();

        public RunResult Run(
            Document doc,
            ViewSheet sheet,
            List<ViewOnSheetItem> allItems,
            OverflowHandlingMode overflowMode,
            GapSettings gapSettings,
            double rowToleranceMm,
            RowAlignment rowAlignment,
            BlockAlignmentH columnAlignH,
            BlockAlignmentV columnAlignV,
            RowFillStrategy fillStrategy,
            LeftoverGroupMode leftoverGroupMode,
            double columnToleranceMm,
            BlockAlignmentH withinColumnAlign,
            IReadOnlyList<PackGroupSpec>? groups,
            ViewOrderMode viewOrderMode,
            AlignDistributeSettings? alignDistribute,
            ViewTitleSettings? viewTitles,
            PlaceableRegion? region,
            ObservableCollection<LogEntry> log)
        {
            var result = new RunResult { TotalViews = allItems.Count };

            if (region == null)
            {
                result.Success = false;
                result.ErrorMessage = "No title block detected on this sheet (or its geometry could not be read) — Run skipped, no changes made.";
                log.Add(new LogEntry(LogLevel.Warning, result.ErrorMessage));
                return result;
            }

            var ticked = allItems.Where(i => i.IsChecked).ToList();
            var unticked = allItems.Where(i => !i.IsChecked).ToList();
            result.Selected = ticked.Count;

            if (overflowMode != OverflowHandlingMode.PlaceWhatsPlaceable)
            {
                log.Add(new LogEntry(LogLevel.Warning,
                    $"Overflow mode '{overflowMode}' is not yet implemented — falling back to Place What's Placeable."));
                overflowMode = OverflowHandlingMode.PlaceWhatsPlaceable;
            }

            log.Add(new LogEntry(LogLevel.Info, $"Row fill strategy: {fillStrategy}."));

            log.Add(new LogEntry(LogLevel.Info, viewOrderMode switch
            {
                ViewOrderMode.KeepMyOrder => "View order: keep my order (in-order rows).",
                ViewOrderMode.BubbleNumber => "View order: bubble number (sections sorted by detail number).",
                ViewOrderMode.ReadingOrder => "View order: reading order (position on parent view).",
                _ => "View order: best fit (your order breaks ties)."
            }));
            if (groups != null && groups.Count > 0)
                log.Add(new LogEntry(LogLevel.Info, "Groups in placement order: " +
                    string.Join(" → ", groups.Select(g => g.Rule == GroupPlacementRule.NewRow ? g.Name : $"{g.Name} ({g.Rule})")) + "."));

            log.Add(new LogEntry(LogLevel.Info,
                $"Run started — {ticked.Count} selected, {unticked.Count} to remove."));

            using var tx = new Transaction(doc, "Sheet Auto Rearrange");
            try
            {
                var txStatus = tx.Start();
                if (txStatus != TransactionStatus.Started)
                {
                    result.Success = false;
                    result.ErrorMessage = $"Transaction failed to start (status: {txStatus}).";
                    log.Add(new LogEntry(LogLevel.Error, result.ErrorMessage));
                    return result;
                }

                foreach (var item in unticked)
                {
                    ToolCancellation.CheckCurrent();
                    try
                    {
                        doc.Delete(item.ViewportId);
                        item.FitStatus = ViewFitStatus.NotSelected;
                        result.Removed++;
                        log.Add(new LogEntry(LogLevel.Info, $"Removed from sheet: {item.ViewName} (viewport {item.ViewportId.Value})."));
                    }
                    catch (OperationCanceledException)
                    {
                        throw; // user cancel: never swallowed as a failure
                    }
                    catch (Exception ex)
                    {
                        log.Add(new LogEntry(LogLevel.Warning, $"Could not remove '{item.ViewName}': {ex.Message}"));
                    }
                }

                // V032: titles first, so the footprints packed below are the real ones.
                if (viewTitles != null && viewTitles.AnyOn)
                    ViewTitleService.ApplyToViewports(doc, ticked, viewTitles, log);
                ViewTitleService.ApplyLayout(ticked, viewTitles);
                var effective = ViewTitleService.EffectiveRowSettings(viewTitles, rowAlignment, alignDistribute);
                rowAlignment = effective.Row;
                alignDistribute = effective.Align;
                if (effective.Note != null)
                    log.Add(new LogEntry(LogLevel.Info, effective.Note));

                var packNotes = new List<PackNote>();
                List<PackedViewPlacement> placements = _sheetOrderService.Pack(
                    ticked, region, gapSettings,
                    rowToleranceMm, rowAlignment, columnAlignH, columnAlignV,
                    fillStrategy, leftoverGroupMode, columnToleranceMm, withinColumnAlign,
                    groups, viewOrderMode, alignDistribute, packNotes);

                foreach (var note in packNotes)
                    log.Add(new LogEntry(note.IsWarning ? LogLevel.Warning : LogLevel.Info, note.Message));

                log.Add(new LogEntry(LogLevel.Info, $"Packing complete — {placements.Count(p => p.Fits)} fit, {placements.Count(p => !p.Fits)} overflow."));

                foreach (var placement in placements)
                {
                    ToolCancellation.CheckCurrent();
                    try
                    {
                        if (doc.GetElement(placement.Item.ViewportId) is Viewport vp)
                        {
                            XYZ currentCenter = vp.GetBoxCenter();
                            // V032: NewCenter is the footprint's centre; the box sits at an offset in it.
                            XYZ delta = placement.NewCenter + placement.Item.BoxCenterOffsetFt - currentCenter;
                            ElementTransformUtils.MoveElement(doc, vp.Id, delta);

                            if (placement.Fits)
                            {
                                placement.Item.FitStatus = ViewFitStatus.Fits;
                                result.PlacedSuccessfully++;
                                log.Add(new LogEntry(LogLevel.Success, $"Placed: {placement.Item.ViewName}."));
                            }
                            else
                            {
                                placement.Item.FitStatus = ViewFitStatus.Overflow;
                                result.FailedToFit++;
                                log.Add(new LogEntry(LogLevel.Warning, $"'{placement.Item.ViewName}' does not fit — placed below the sheet (Place What's Placeable)."));
                            }
                        }
                    }
                    catch (OperationCanceledException)
                    {
                        throw; // user cancel: never swallowed as a failure
                    }
                    catch (Exception ex)
                    {
                        placement.Item.FitStatus = ViewFitStatus.Overflow;
                        result.FailedToFit++;
                        log.Add(new LogEntry(LogLevel.Error, $"Failed to place '{placement.Item.ViewName}': {ex.Message}"));
                    }
                }

                // V032.2: post-pass — align section view bottoms by their crop region.
                if (viewTitles != null && viewTitles.CropAlignBottoms)
                    ApplyCropAlignBottoms(doc, placements.Where(p => p.Fits).ToList(), rowToleranceMm, log);

                var commitStatus = tx.Commit();
                if (commitStatus != TransactionStatus.Committed)
                {
                    result.Success = false;
                    result.ErrorMessage = $"Transaction failed to commit (status: {commitStatus}).";
                    log.Add(new LogEntry(LogLevel.Error, result.ErrorMessage));
                    return result;
                }

                result.Success = true;
                log.Add(new LogEntry(LogLevel.Success,
                    $"Run complete — {result.PlacedSuccessfully} placed | {result.Removed} removed | {result.FailedToFit} failed."));
                return result;
            }
            catch (OperationCanceledException)
            {
                throw; // user cancel: never swallowed as a failure
            }
            catch (Exception ex)
            {
                if (tx.HasStarted() && !tx.HasEnded())
                    tx.RollBack();

                result.Success = false;
                result.ErrorMessage = ex.Message;
                log.Add(new LogEntry(LogLevel.Error, $"Run failed, rolled back: {ex.Message}"));
                return result;
            }
        }
        /// <summary>
        /// V032.2: within each row of placed views, shifts every section view that has a crop region
        /// so that their crop region bottom edges line up at the lowest crop bottom in that row.
        /// </summary>
        private static void ApplyCropAlignBottoms(Document doc, List<PackedViewPlacement> fitted,
            double rowToleranceMm, ObservableCollection<LogEntry> log)
        {
            const double MmToFeet = 1.0 / 304.8;
            double tol = Math.Max(0, rowToleranceMm) * MmToFeet;

            // Group placed views into rows by Y proximity of their centres.
            var sorted = fitted.OrderByDescending(p => p.NewCenter.Y).ToList();
            var rows = new List<List<PackedViewPlacement>>();
            foreach (var p in sorted)
            {
                bool added = false;
                foreach (var row in rows)
                {
                    if (Math.Abs(row[0].NewCenter.Y - p.NewCenter.Y) <= tol)
                    {
                        row.Add(p);
                        added = true;
                        break;
                    }
                }
                if (!added)
                    rows.Add(new List<PackedViewPlacement> { p });
            }

            int alignedCount = 0;
            foreach (var row in rows)
            {
                // Only section views with crop regions participate.
                var sections = row.Where(p => p.Item.HasCropRegion
                    && p.Item.ViewType == ViewType.Section).ToList();
                if (sections.Count < 2) continue;

                // The crop bottom in sheet space = viewport box bottom + CropMinYFt.
                // After placement, the box centre is at NewCenter + BoxCenterOffsetFt,
                // so box bottom = centreY - BoxHeightFt/2.
                double LowestCropBottom(PackedViewPlacement p)
                {
                    double boxBottomY = p.NewCenter.Y + p.Item.BoxCenterOffsetFt.Y - p.Item.BoxHeightFt / 2.0;
                    return boxBottomY + p.Item.CropMinYFt;
                }

                double targetBottom = sections.Min(LowestCropBottom);

                foreach (var p in sections)
                {
                    double currentBottom = LowestCropBottom(p);
                    double dy = targetBottom - currentBottom;
                    if (Math.Abs(dy) < 1e-6) continue;
                    if (doc.GetElement(p.Item.ViewportId) is Viewport vp)
                    {
                        ElementTransformUtils.MoveElement(doc, vp.Id, new XYZ(0, dy, 0));
                        alignedCount++;
                    }
                }
            }

            if (alignedCount > 0)
                log.Add(new LogEntry(LogLevel.Info, $"Crop region bottom alignment: {alignedCount} section view(s) adjusted."));
        }
    }
}
