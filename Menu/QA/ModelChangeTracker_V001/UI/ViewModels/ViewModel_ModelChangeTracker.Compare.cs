using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using CommunityToolkit.Mvvm.Input;
using Revit26_Plugin_Revised.ModelChangeTracker.V001.Core;
using Revit26_Plugin_Revised.ModelChangeTracker.V001.Infrastructure;
using Revit26_Plugin_Revised.Shared.Models;
using Revit26_Plugin_Revised.Shared.Services;
using MctChangeType = Revit26_Plugin_Revised.ModelChangeTracker.V001.Core.ChangeType;

namespace Revit26_Plugin_Revised.ModelChangeTracker.V001
{
    public partial class ViewModel_ModelChangeTracker
    {
        /// <summary>
        /// The two sides of a comparison: a snapshot on the left (A) and either a second
        /// snapshot (B) or the current model on the right.
        /// </summary>
        internal sealed class CompareSides
        {
            /// <summary>Snapshot used as the "before" side.</summary>
            public SnapshotInfo Left { get; set; }

            /// <summary>Snapshot used as the "after" side, or null when comparing against the current model.</summary>
            public SnapshotInfo Right { get; set; }

            /// <summary>Human-readable description of the comparison, e.g. "A → B" names.</summary>
            public string Description { get; set; }

            /// <summary>True when the right side is the live model rather than a snapshot.</summary>
            public bool RightIsCurrentModel => Right == null;
        }

        /// <summary>
        /// Resolves and validates the two sides of the comparison for the current mode.
        /// Returns null (after logging the reason) when the selection is not usable.
        /// </summary>
        /// <param name="warn">When true, scope and date mismatches are logged as warnings.</param>
        internal CompareSides ResolveCompareSides(bool warn)
        {
            if (CompareVsSnapshot)
            {
                SnapshotInfo a = SnapshotA;
                SnapshotInfo b = SecondSnapshot;

                if (a == null || b == null)
                {
                    AddLog(LogLevel.Warning, Snapshots.Count < 2
                        ? "Comparing two snapshots needs at least two snapshots of this model. Take another snapshot first."
                        : "Select snapshot A (before) and snapshot B (after) to compare.");
                    return null;
                }

                if (string.Equals(a.FilePath, b.FilePath, StringComparison.OrdinalIgnoreCase))
                {
                    AddLog(LogLevel.Warning, "Snapshot A and snapshot B are the same snapshot — nothing to compare.");
                    return null;
                }

                if (warn)
                {
                    if (a.SnapshotDate > b.SnapshotDate)
                    {
                        AddLog(LogLevel.Warning,
                            $"Snapshot A ({a.SnapshotDate.ToLocalTime():yyyy-MM-dd HH:mm}) is newer than snapshot B " +
                            $"({b.SnapshotDate.ToLocalTime():yyyy-MM-dd HH:mm}). Added and deleted are reported relative to A, " +
                            "so the result reads backwards. Use Swap A/B to reverse it.");
                    }

                    if (!string.Equals(a.ScopeMode, b.ScopeMode, StringComparison.OrdinalIgnoreCase))
                    {
                        AddLog(LogLevel.Warning,
                            $"Scope modes differ (A: {a.ScopeMode}, B: {b.ScopeMode}). Elements outside both scopes " +
                            "will be reported as added or deleted.");
                    }
                    else if (!string.Equals(a.ScopeDetail, b.ScopeDetail, StringComparison.OrdinalIgnoreCase))
                    {
                        AddLog(LogLevel.Warning,
                            $"Scope detail differs (A: {a.ScopeDetail}, B: {b.ScopeDetail}). Elements outside both scopes " +
                            "will be reported as added or deleted.");
                    }
                }

                return new CompareSides
                {
                    Left = a,
                    Right = b,
                    Description = $"A: {a.DisplayName} ({a.SnapshotDate.ToLocalTime():yyyy-MM-dd HH:mm})" +
                                  $"  →  B: {b.DisplayName} ({b.SnapshotDate.ToLocalTime():yyyy-MM-dd HH:mm})"
                };
            }

            SnapshotInfo baseline = Snapshots.FirstOrDefault(s => s.IsBaseline) ?? SelectedSnapshot;
            if (baseline == null)
            {
                AddLog(LogLevel.Warning, "No baseline selected. Take a snapshot and set it as baseline first.");
                return null;
            }

            return new CompareSides
            {
                Left = baseline,
                Right = null,
                Description = $"Baseline: {baseline.DisplayName} " +
                              $"({baseline.SnapshotDate.ToLocalTime():yyyy-MM-dd HH:mm})  →  current model"
            };
        }

        /// <summary>
        /// Swaps snapshot A and snapshot B in snapshot-vs-snapshot mode.
        /// </summary>
        [RelayCommand]
        private void SwapSnapshots()
        {
            (SnapshotA, SecondSnapshot) = (SecondSnapshot, SnapshotA);
            AddLog(LogLevel.Info, "Swapped snapshot A and B.");
        }

        /// <summary>
        /// Compares the baseline snapshot against the current model, or snapshot A against snapshot B.
        /// </summary>
        [RelayCommand]
        private void Compare()
        {
            RunCompare(isRecompare: false);
        }

        /// <summary>
        /// Re-runs the last comparison with the same settings.
        /// </summary>
        [RelayCommand]
        private void ReCompare()
        {
            RunCompare(isRecompare: true);
        }

        private void RunCompare(bool isRecompare)
        {
            if (IsRunning) return;

            CompareSides sides = ResolveCompareSides(warn: !isRecompare);
            if (sides == null) return;

            SnapshotInfo baseline = sides.Left;

            // Sync staleness only matters when the right side is the live model.
            if (!isRecompare && sides.RightIsCurrentModel && SyncStalenessChecker.IsStale(_doc, 30))
            {
                var elapsed = SyncStalenessChecker.GetTimeSinceLastSync(_doc);
                string ageText = SyncStalenessChecker.FormatStaleness(elapsed);

                var dlg = new TaskDialog(ToolCatalog.ModelChangeTracker.Name)
                {
                    MainIcon = TaskDialogIcon.TaskDialogIconWarning,
                    MainInstruction = $"Last sync was {ageText}.",
                    MainContent = "The model may contain local changes not yet synchronised to central. Compare results may differ from what other users see.",
                    CommonButtons = TaskDialogCommonButtons.None
                };
                dlg.AddCommandLink(TaskDialogCommandLinkId.CommandLink1, "Compare Anyway");
                dlg.AddCommandLink(TaskDialogCommandLinkId.CommandLink2, "Cancel");

                if (dlg.Show() != TaskDialogResult.CommandLink1) return;
            }

            if (_colorViewActive) RemoveColorView();

            var run = BeginRun(ToolCatalog.ModelChangeTracker);

            try
            {
                AddLog(LogLevel.Info, sides.RightIsCurrentModel
                    ? $"Comparing baseline \"{baseline.DisplayName}\" against the current model…"
                    : $"Comparing \"{baseline.DisplayName}\" (A) against \"{sides.Right.DisplayName}\" (B)…");
                run.Report(5, 100, "Loading snapshot A…");

                var store = new SnapshotStore(baseline.FilePath);
                List<SnapshotRecord> baselineRecords = store.ReadElements();
                var acceptances = store.ReadAcceptances();

                List<SnapshotRecord> currentRecords;

                if (sides.RightIsCurrentModel)
                {
                    AddLog(LogLevel.Info, "Collecting current model elements…");
                    run.Report(15, 100, "Collecting current elements…");

                    List<ElementId> elementIds = CollectByScope();
                    var ignoreSet = GetIgnoreSet();
                    currentRecords = new List<SnapshotRecord>(elementIds.Count);

                    for (int i = 0; i < elementIds.Count; i++)
                    {
                        run.Check();
                        Element elem = _doc.GetElement(elementIds[i]);
                        SnapshotRecord rec = ElementSnapper.Snap(elem, ignoreSet);
                        if (rec != null) currentRecords.Add(rec);

                        if (i % 200 == 0)
                            run.Report(15 + (int)(50.0 * i / elementIds.Count), 100, $"Snapping {i:N0}/{elementIds.Count:N0}…");
                    }

                    AddLog(LogLevel.Info, $"Current model: {currentRecords.Count:N0} elements.");
                }
                else
                {
                    AddLog(LogLevel.Info, $"Loading snapshot B \"{sides.Right.DisplayName}\"…");
                    run.Report(15, 100, "Loading snapshot B…");
                    var store2 = new SnapshotStore(sides.Right.FilePath);
                    currentRecords = store2.ReadElements();
                    AddLog(LogLevel.Info,
                        $"Snapshot A: {baselineRecords.Count:N0} elements, snapshot B: {currentRecords.Count:N0} elements.");
                }

                // Detect changes
                run.Report(70, 100, "Detecting changes…");
                var enabledClasses = GetEnabledClasses();

                List<ChangeRow> changes = ChangeDetector.Detect(
                    baselineRecords, currentRecords, enabledClasses, acceptances,
                    (done, total) => run.Report(70 + (int)(20.0 * done / Math.Max(total, 1)), 100, $"Comparing {done:N0}/{total:N0}…"));

                // Fill in ChangedBy for modified/added elements (worksharing info).
                // Snapshots do not store the last-changed-by user, so in snapshot-vs-snapshot
                // mode this is read from the live model for elements that still exist there —
                // it is the current owner of the last change, not necessarily the change between A and B.
                if (_doc.IsWorkshared)
                {
                    run.Report(90, 100, "Reading worksharing info…");
                    FillChangedBy(changes, sides, run);
                }

                // Update results
                _dispatcher.Invoke(() =>
                {
                    Results.Clear();
                    foreach (var row in changes) Results.Add(row);

                    MetricsTotal = baselineRecords.Count;
                    MetricsUnchanged = baselineRecords.Count - changes.Select(c => c.UniqueId).Distinct().Count();
                    if (MetricsUnchanged < 0) MetricsUnchanged = 0;
                    CompareTargetText = sides.Description;
                    UpdateMetrics();
                    FilteredResults.Refresh();
                });

                run.Report(100, 100, "Compare complete.");
                AddLog(LogLevel.Success, $"Found {changes.Count:N0} changes ({MetricsModified} modified, {MetricsAdded} added, {MetricsDeleted} deleted).");
                UpdateSyncAge();
                _dispatcher.Invoke(BuildCategoryChart);
            }
            catch (OperationCanceledException)
            {
                AddLog(LogLevel.Warning, "Compare cancelled.");
            }
            catch (Exception ex)
            {
                AddLog(LogLevel.Error, $"Compare failed: {ex.Message}");
                ToolGuard.Report(typeof(ViewModel_ModelChangeTracker), ex);
            }
            finally
            {
                EndRun(run);
            }
        }

        /// <summary>
        /// Fills <see cref="ChangeRow.ChangedBy"/> from worksharing data for rows whose element
        /// still exists in the current model. In snapshot-vs-snapshot mode elements are resolved
        /// by UniqueId, because snapshot ElementIds may belong to other elements now.
        /// </summary>
        private void FillChangedBy(List<ChangeRow> changes, CompareSides sides, ToolCancellation run)
        {
            var rowsById = new Dictionary<ElementId, List<ChangeRow>>();
            int missing = 0;

            foreach (var row in changes)
            {
                if (row.ChangeType == MctChangeType.Deleted) continue;

                ElementId id;
                if (sides.RightIsCurrentModel)
                {
                    id = new ElementId(row.ElementId);
                }
                else
                {
                    Element elem = string.IsNullOrEmpty(row.UniqueId) ? null : _doc.GetElement(row.UniqueId);
                    if (elem == null)
                    {
                        missing++;
                        continue;
                    }
                    id = elem.Id;
                }

                if (!rowsById.TryGetValue(id, out var list))
                {
                    list = new List<ChangeRow>();
                    rowsById[id] = list;
                }
                list.Add(row);
            }

            if (rowsById.Count == 0)
            {
                if (missing > 0)
                    AddLog(LogLevel.Info, $"Changed By unavailable: {missing:N0} element(s) are not in the current model.");
                return;
            }

            var changedByMap = WorksharingReader.GetLastChangedByBatch(
                _doc, rowsById.Keys.ToList(),
                (done, total) => run.Report(90 + (int)(8.0 * done / Math.Max(total, 1)), 100, $"Worksharing {done:N0}/{total:N0}…"));

            foreach (var kvp in rowsById)
            {
                if (!changedByMap.TryGetValue(kvp.Key, out string user)) continue;
                foreach (var row in kvp.Value) row.ChangedBy = user;
            }

            if (!sides.RightIsCurrentModel)
            {
                AddLog(LogLevel.Info,
                    missing > 0
                        ? $"Changed By read from the current model (last change owner); {missing:N0} element(s) no longer exist there."
                        : "Changed By read from the current model (last change owner), not from the snapshots.");
            }
        }

        /// <summary>
        /// Accepts the selected changes and records them in snapshot A's SQLite file.
        /// </summary>
        [RelayCommand]
        private void Accept()
        {
            var selected = Results.Where(r => r.IsSelected && r.AcceptanceStatus != "Accepted").ToList();
            if (selected.Count == 0)
            {
                AddLog(LogLevel.Warning, "No pending changes selected to accept.");
                return;
            }

            CompareSides sides = ResolveCompareSides(warn: false);
            if (sides == null) return;

            try
            {
                var store = new SnapshotStore(sides.Left.FilePath);
                string user = _uiApp.Application.Username;
                string note = AcceptNote ?? "";

                foreach (var row in selected)
                {
                    store.WriteAcceptance(row.UniqueId, row.ParameterName, user, note, null);
                    row.AcceptanceStatus = "Accepted";
                }

                AddLog(LogLevel.Success, $"Accepted {selected.Count} change(s) against \"{sides.Left.DisplayName}\".");
                UpdateMetrics();
            }
            catch (Exception ex)
            {
                AddLog(LogLevel.Error, $"Accept failed: {ex.Message}");
            }
        }

        /// <summary>
        /// Selects all visible result rows.
        /// </summary>
        [RelayCommand]
        private void SelectAll()
        {
            foreach (ChangeRow row in FilteredResults)
                row.IsSelected = true;
            HasSelectedChanges = true;
        }

        /// <summary>
        /// Clears selection on all result rows.
        /// </summary>
        [RelayCommand]
        private void ClearSelection()
        {
            foreach (var row in Results) row.IsSelected = false;
            HasSelectedChanges = false;
        }

        /// <summary>
        /// Exports compare results to Excel.
        /// </summary>
        [RelayCommand]
        private void ExportExcel()
        {
            if (Results.Count == 0)
            {
                AddLog(LogLevel.Warning, "No results to export.");
                return;
            }

            try
            {
                CompareSides sides = ResolveCompareSides(warn: false);
                var meta = sides != null
                    ? new SnapshotStore(sides.Left.FilePath).ReadMeta()
                    : new Dictionary<string, string>();

                // Name both sides in the report header.
                meta["CompareTarget"] = !string.IsNullOrEmpty(CompareTargetText)
                    ? CompareTargetText
                    : sides?.Description ?? "";

                string exportFolder = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                    "ModelChangeTracker_Reports");

                string filePath = ExcelExporter.Export(exportFolder, Results.ToList(), meta);
                AddLog(LogLevel.Success, $"Exported to: {filePath}");

                try { System.Diagnostics.Process.Start("explorer.exe", $"/select,\"{filePath}\""); }
                catch { /* non-critical */ }
            }
            catch (Exception ex)
            {
                AddLog(LogLevel.Error, $"Export failed: {ex.Message}");
            }
        }

        /// <summary>
        /// Toggles color view overlay on changed elements.
        /// </summary>
        [RelayCommand]
        private void ColorView()
        {
            if (Results.Count == 0)
            {
                AddLog(LogLevel.Warning, "No results to highlight.");
                return;
            }

            if (_colorViewActive)
            {
                RemoveColorView();
                AddLog(LogLevel.Info, "Color view removed.");
            }
            else
            {
                var rows = Results.ToList();
                RunOnRevitThread(() =>
                {
                    try
                    {
                        int applied = ColorViewOverlay.Apply(_doc, _doc.ActiveView, rows);
                        _colorViewActive = applied > 0;
                        int wanted = rows.Select(r => r.UniqueId).Distinct().Count();

                        _dispatcher.Invoke(() =>
                        {
                            if (applied == 0)
                            {
                                AddLog(LogLevel.Warning,
                                    "Color view: none of the changed elements exist in the current model (expected when comparing two old snapshots).");
                            }
                            else if (applied < wanted)
                            {
                                AddLog(LogLevel.Success,
                                    $"Color view applied to {applied:N0} of {wanted:N0} changed elements " +
                                    $"({wanted - applied:N0} not in the current model). Red = modified/deleted, Green = added.");
                            }
                            else
                            {
                                AddLog(LogLevel.Success, "Color view applied. Red = modified/deleted, Green = added.");
                            }
                        });
                    }
                    catch (Exception ex)
                    {
                        _dispatcher.Invoke(() => AddLog(LogLevel.Error, $"Color view failed: {ex.Message}"));
                    }
                });
            }
        }
    }
}
