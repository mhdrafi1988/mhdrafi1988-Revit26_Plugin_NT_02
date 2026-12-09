using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using CommunityToolkit.Mvvm.Input;
using Revit26_Plugin_Revised.ModelChangeTracker.V001.Core;
using Revit26_Plugin_Revised.ModelChangeTracker.V001.Infrastructure;
using Revit26_Plugin_Revised.Shared.Models;
using Revit26_Plugin_Revised.Shared.Services;

namespace Revit26_Plugin_Revised.ModelChangeTracker.V001
{
    public partial class ViewModel_ModelChangeTracker
    {
        /// <summary>
        /// Takes a snapshot of the current model state based on the selected scope.
        /// </summary>
        [RelayCommand]
        private void TakeSnapshot()
        {
            if (IsRunning) return;

            string name = string.IsNullOrWhiteSpace(SnapshotDisplayName)
                ? $"Snapshot {DateTime.Now:yyyy-MM-dd HH:mm}"
                : SnapshotDisplayName.Trim();

            var run = BeginRun(ToolCatalog.ModelChangeTracker);

            try
            {
                AddLog(LogLevel.Info, $"Taking snapshot \"{name}\"…");
                run.Report(0, 100, "Collecting elements…");

                // Collect element ids based on scope
                List<ElementId> elementIds = CollectByScope();
                AddLog(LogLevel.Info, $"Collected {elementIds.Count:N0} elements.");

                // Snap each element
                run.Report(10, 100, "Snapping elements…");
                var ignoreSet = GetIgnoreSet();
                var records = new List<SnapshotRecord>(elementIds.Count);
                int total = elementIds.Count;

                for (int i = 0; i < total; i++)
                {
                    run.Check();

                    Element elem = _doc.GetElement(elementIds[i]);
                    SnapshotRecord rec = ElementSnapper.Snap(elem, ignoreSet);
                    if (rec != null) records.Add(rec);

                    if (i % 200 == 0)
                        run.Report(10 + (int)(80.0 * i / total), 100, $"Snapping {i:N0}/{total:N0}…");
                }

                // Build metadata
                var meta = new Dictionary<string, string>
                {
                    ["DisplayName"] = name,
                    ["Notes"] = SnapshotNotes ?? "",
                    ["SnapshotDate"] = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
                    ["User"] = _uiApp.Application.Username,
                    ["ScopeMode"] = GetScopeModeName(),
                    ["ScopeDetail"] = GetScopeDetail(),
                    ["ElementCount"] = records.Count.ToString(CultureInfo.InvariantCulture),
                    ["ModelGUID"] = GetModelGuid(),
                    ["ModelName"] = _doc.Title ?? "Untitled",
                    ["IsPinned"] = "false"
                };

                // Write to SQLite
                run.Report(90, 100, "Saving snapshot…");
                string safeName = string.Join("_", name.Split(Path.GetInvalidFileNameChars()));
                if (safeName.Length > 100) safeName = safeName[..100];
                string fileName = $"{safeName}_{DateTime.Now:yyyyMMdd_HHmmss}.sqlite";
                string filePath = Path.Combine(_snapshotFolder, fileName);

                var store = new SnapshotStore(filePath);
                store.CreateSnapshot(meta, records);

                MetricsTotal = records.Count;
                AddLog(LogLevel.Success, $"Snapshot saved: {records.Count:N0} elements → {fileName}");
                run.Report(100, 100, "Snapshot complete.");

                SyncStalenessChecker.MarkSynced(_doc);
                UpdateSyncAge();
                RefreshSnapshots();
            }
            catch (OperationCanceledException)
            {
                AddLog(LogLevel.Warning, "Snapshot cancelled.");
            }
            catch (Exception ex)
            {
                AddLog(LogLevel.Error, $"Snapshot failed: {ex.Message}");
                ToolGuard.Report(typeof(ViewModel_ModelChangeTracker), ex);
            }
            finally
            {
                EndRun(run);
            }
        }

        /// <summary>
        /// Sets the selected snapshot as the baseline for comparison.
        /// </summary>
        [RelayCommand]
        private void SetBaseline()
        {
            if (SelectedSnapshot == null) return;

            foreach (var s in Snapshots) s.IsBaseline = false;
            SelectedSnapshot.IsBaseline = true;
            AddLog(LogLevel.Info, $"Baseline set: {SelectedSnapshot.DisplayName}");
        }

        /// <summary>
        /// Toggles the pinned state of the selected snapshot.
        /// </summary>
        [RelayCommand]
        private void TogglePin()
        {
            if (SelectedSnapshot == null) return;

            bool newState = !SelectedSnapshot.IsPinned;
            SelectedSnapshot.IsPinned = newState;

            try
            {
                var store = new SnapshotStore(SelectedSnapshot.FilePath);
                store.SetPinned(newState);
                AddLog(LogLevel.Info, newState
                    ? $"Pinned: {SelectedSnapshot.DisplayName}"
                    : $"Unpinned: {SelectedSnapshot.DisplayName}");
            }
            catch (Exception ex)
            {
                AddLog(LogLevel.Error, $"Pin toggle failed: {ex.Message}");
            }
        }

        /// <summary>
        /// Deletes the selected snapshot file.
        /// </summary>
        [RelayCommand]
        private void DeleteSnapshot()
        {
            if (SelectedSnapshot == null) return;

            if (SelectedSnapshot.IsPinned)
            {
                AddLog(LogLevel.Warning, "Cannot delete a pinned snapshot. Unpin it first.");
                return;
            }

            var result = MessageBox.Show(
                $"Delete snapshot \"{SelectedSnapshot.DisplayName}\"?\nThis cannot be undone.",
                ToolCatalog.ModelChangeTracker.Name,
                MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes) return;

            try
            {
                File.Delete(SelectedSnapshot.FilePath);
                AddLog(LogLevel.Info, $"Deleted: {SelectedSnapshot.DisplayName}");
                RefreshSnapshots();
            }
            catch (Exception ex)
            {
                AddLog(LogLevel.Error, $"Delete failed: {ex.Message}");
            }
        }

        // ── Helpers ──────────────────────────────────────────────────────────

        internal void RefreshSnapshots()
        {
            // Remember the current selections by file path: the list is rebuilt from disk,
            // so the SnapshotInfo instances the UI is bound to are replaced.
            string prevSelected = SelectedSnapshot?.FilePath;
            string prevA = SnapshotA?.FilePath;
            string prevB = SecondSnapshot?.FilePath;
            string prevBaseline = Snapshots.FirstOrDefault(s => s.IsBaseline)?.FilePath;

            Snapshots.Clear();
            SnapshotA = null;
            SecondSnapshot = null;
            SelectedSnapshot = null;

            if (!Directory.Exists(_snapshotFolder)) return;

            var files = Directory.GetFiles(_snapshotFolder, "*.sqlite")
                .OrderByDescending(f => File.GetLastWriteTimeUtc(f));

            SnapshotInfo firstBaseline = null;
            foreach (string file in files)
            {
                try
                {
                    var info = SnapshotStore.ReadSnapshotInfo(file);
                    Snapshots.Add(info);
                    firstBaseline ??= info;
                }
                catch { /* skip corrupt file */ }
            }

            SnapshotInfo restoredBaseline = FindByPath(prevBaseline);
            if (restoredBaseline != null)
                restoredBaseline.IsBaseline = true;
            else if (firstBaseline != null && !Snapshots.Any(s => s.IsBaseline))
                firstBaseline.IsBaseline = true;

            SnapshotA = FindByPath(prevA);
            SecondSnapshot = FindByPath(prevB);
            SelectedSnapshot = FindByPath(prevSelected) ?? (Snapshots.Count > 0 ? Snapshots[0] : null);

            // In snapshot-vs-snapshot mode, keep a usable pair selected after a refresh.
            if (CompareVsSnapshot)
            {
                if (SecondSnapshot == null && Snapshots.Count > 0) SecondSnapshot = Snapshots[0];
                if (SnapshotA == null && Snapshots.Count > 1)
                    SnapshotA = Snapshots.FirstOrDefault(s => s != SecondSnapshot);
            }
        }

        /// <summary>
        /// Returns the snapshot in <see cref="Snapshots"/> with the given file path, or null.
        /// </summary>
        private SnapshotInfo FindByPath(string filePath)
        {
            if (string.IsNullOrEmpty(filePath)) return null;
            return Snapshots.FirstOrDefault(s =>
                string.Equals(s.FilePath, filePath, StringComparison.OrdinalIgnoreCase));
        }

        internal List<ElementId> CollectByScope()
        {
            if (IsScopeSheets)
            {
                var sheets = new FilteredElementCollector(_doc)
                    .OfClass(typeof(ViewSheet))
                    .Cast<ViewSheet>()
                    .ToList();

                if (SelectedSheetSet != "(All Sheets)" && !string.IsNullOrEmpty(SelectedSheetSet))
                {
                    sheets = sheets.Where(s =>
                    {
                        var param = s.LookupParameter("Sheet Issue Date");
                        return param?.AsString() == SelectedSheetSet;
                    }).ToList();
                }

                return ScopeCollector.CollectFromSheets(_doc, sheets);
            }

            if (IsScope3DView)
            {
                var view = new FilteredElementCollector(_doc)
                    .OfClass(typeof(View3D))
                    .Cast<View3D>()
                    .FirstOrDefault(v => v.Name == SelectedView3D && !v.IsTemplate);

                if (view == null) return new List<ElementId>();
                return ScopeCollector.CollectFrom3DView(_doc, view.Id);
            }

            if (IsScopeCategories)
            {
                var allCats = ScopeCollector.GetModelCategories(_doc);
                var selectedNames = CategoryItems.Where(c => c.IsSelected).Select(c => c.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
                var bics = allCats.Where(c => selectedNames.Contains(c.Name)).Select(c => c.Bic).ToList();
                return ScopeCollector.CollectFromCategories(_doc, bics);
            }

            return new List<ElementId>();
        }

        private string GetScopeModeName()
        {
            if (IsScopeSheets) return "Sheets";
            if (IsScope3DView) return "3D View";
            if (IsScopeCategories) return "Categories";
            return "Unknown";
        }

        private string GetScopeDetail()
        {
            if (IsScopeSheets) return SelectedSheetSet ?? "(All Sheets)";
            if (IsScope3DView) return SelectedView3D ?? "";
            if (IsScopeCategories)
            {
                var selected = CategoryItems.Where(c => c.IsSelected).Select(c => c.Name).ToList();
                return selected.Count > 5
                    ? $"{selected.Count} categories"
                    : string.Join(", ", selected);
            }
            return "";
        }

        private string GetModelGuid()
        {
            try
            {
                var cloudPath = _doc.GetCloudModelPath();
                if (cloudPath != null) return cloudPath.GetModelGUID().ToString();
            }
            catch { /* not cloud */ }

            return _doc.ProjectInformation?.UniqueId ?? "local";
        }
    }
}
