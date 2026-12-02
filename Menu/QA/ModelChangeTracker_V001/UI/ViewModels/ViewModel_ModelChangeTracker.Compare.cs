using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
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
        /// Compares the baseline snapshot against the current model or a second snapshot.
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

            // Find the "left" snapshot: in snapshot-vs-snapshot mode use SnapshotA if set,
            // otherwise fall back to the baseline or selected snapshot.
            SnapshotInfo baseline = CompareVsSnapshot && SnapshotA != null
                ? SnapshotA
                : (Snapshots.FirstOrDefault(s => s.IsBaseline) ?? SelectedSnapshot);
            if (baseline == null)
            {
                AddLog(LogLevel.Warning, "No baseline selected. Take a snapshot and set it as baseline first.");
                return;
            }

            // Sync staleness warning
            if (!isRecompare && SyncStalenessChecker.IsStale(_doc, 30))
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
                AddLog(LogLevel.Info, $"Loading baseline \"{baseline.DisplayName}\"…");
                run.Report(5, 100, "Loading baseline…");

                var store = new SnapshotStore(baseline.FilePath);
                List<SnapshotRecord> baselineRecords = store.ReadElements();
                var acceptances = store.ReadAcceptances();

                List<SnapshotRecord> currentRecords;

                if (CompareVsCurrent)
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
                    if (SecondSnapshot == null)
                    {
                        AddLog(LogLevel.Warning, "Select a second snapshot to compare against.");
                        return;
                    }

                    AddLog(LogLevel.Info, $"Loading second snapshot \"{SecondSnapshot.DisplayName}\"…");
                    run.Report(15, 100, "Loading second snapshot…");
                    var store2 = new SnapshotStore(SecondSnapshot.FilePath);
                    currentRecords = store2.ReadElements();
                }

                // Detect changes
                run.Report(70, 100, "Detecting changes…");
                var enabledClasses = GetEnabledClasses();

                List<ChangeRow> changes = ChangeDetector.Detect(
                    baselineRecords, currentRecords, enabledClasses, acceptances,
                    (done, total) => run.Report(70 + (int)(20.0 * done / Math.Max(total, 1)), 100, $"Comparing {done:N0}/{total:N0}…"));

                // Fill in ChangedBy for modified/added elements (worksharing info)
                if (CompareVsCurrent && _doc.IsWorkshared)
                {
                    run.Report(90, 100, "Reading worksharing info…");
                    var changedIds = changes
                        .Where(c => c.ChangeType != MctChangeType.Deleted)
                        .Select(c => new ElementId((long)c.ElementId))
                        .Distinct()
                        .ToList();

                    var changedByMap = WorksharingReader.GetLastChangedByBatch(
                        _doc, changedIds,
                        (done, total) => run.Report(90 + (int)(8.0 * done / Math.Max(total, 1)), 100, $"Worksharing {done:N0}/{total:N0}…"));

                    foreach (var row in changes)
                    {
                        if (row.ChangeType == MctChangeType.Deleted) continue;
                        var eid = new ElementId((long)row.ElementId);
                        if (changedByMap.TryGetValue(eid, out string user))
                            row.ChangedBy = user;
                    }
                }

                // Update results
                _dispatcher.Invoke(() =>
                {
                    Results.Clear();
                    foreach (var row in changes) Results.Add(row);

                    MetricsTotal = baselineRecords.Count;
                    MetricsUnchanged = baselineRecords.Count - changes.Select(c => c.UniqueId).Distinct().Count();
                    if (MetricsUnchanged < 0) MetricsUnchanged = 0;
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
        /// Accepts the selected changes and records them in the baseline's SQLite file.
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

            SnapshotInfo baseline = Snapshots.FirstOrDefault(s => s.IsBaseline);
            if (baseline == null)
            {
                AddLog(LogLevel.Warning, "No baseline set.");
                return;
            }

            try
            {
                var store = new SnapshotStore(baseline.FilePath);
                string user = _uiApp.Application.Username;
                string note = AcceptNote ?? "";

                foreach (var row in selected)
                {
                    store.WriteAcceptance(row.UniqueId, row.ParameterName, user, note, null);
                    row.AcceptanceStatus = "Accepted";
                }

                AddLog(LogLevel.Success, $"Accepted {selected.Count} change(s).");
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
                SnapshotInfo baseline = Snapshots.FirstOrDefault(s => s.IsBaseline);
                var meta = baseline != null
                    ? new SnapshotStore(baseline.FilePath).ReadMeta()
                    : new Dictionary<string, string>();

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
                RunOnRevitThread(() =>
                {
                    try
                    {
                        ColorViewOverlay.Apply(_doc, _doc.ActiveView, Results.ToList());
                        _colorViewActive = true;
                        _dispatcher.Invoke(() => AddLog(LogLevel.Success, "Color view applied. Red = modified/deleted, Green = added."));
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
