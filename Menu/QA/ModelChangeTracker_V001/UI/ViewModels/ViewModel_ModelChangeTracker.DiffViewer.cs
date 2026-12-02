using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Revit26_Plugin_Revised.ModelChangeTracker.V001.Core;
using Revit26_Plugin_Revised.ModelChangeTracker.V001.Infrastructure;
using Revit26_Plugin_Revised.Shared.Models;
using MctChangeType = Revit26_Plugin_Revised.ModelChangeTracker.V001.Core.ChangeType;

namespace Revit26_Plugin_Revised.ModelChangeTracker.V001
{
    public partial class ViewModel_ModelChangeTracker
    {
        /// <summary>Parameter diff rows for the selected element.</summary>
        public ObservableCollection<ParamDiffRow> DiffRows { get; } = new();

        [ObservableProperty] private bool _hasDiffRows;
        [ObservableProperty] private string _diffElementHeader;

        /// <summary>
        /// Shows a side-by-side parameter diff for the selected result row.
        /// Loads both baseline and current DataJson, and compares every key.
        /// </summary>
        [RelayCommand]
        private void ViewDiff()
        {
            DiffRows.Clear();
            HasDiffRows = false;

            var selectedRow = Results.FirstOrDefault(r => r.IsSelected);
            if (selectedRow == null)
            {
                AddLog(LogLevel.Warning, "Select a row to view its parameter diff.");
                return;
            }

            try
            {
                SnapshotInfo baseline = CompareVsSnapshot && SnapshotA != null
                    ? SnapshotA
                    : (Snapshots.FirstOrDefault(s => s.IsBaseline) ?? SelectedSnapshot);
                if (baseline == null)
                {
                    AddLog(LogLevel.Warning, "No baseline set.");
                    return;
                }

                var store = new SnapshotStore(baseline.FilePath);
                List<SnapshotRecord> baselineRecords = store.ReadElements();
                var baseRec = baselineRecords.FirstOrDefault(r => r.UniqueId == selectedRow.UniqueId);

                Dictionary<string, string> oldParams = baseRec != null
                    ? ParseDataJson(baseRec.DataJson)
                    : new Dictionary<string, string>();

                Dictionary<string, string> newParams;

                if (CompareVsCurrent)
                {
                    var elem = _doc.GetElement(selectedRow.UniqueId);
                    if (elem != null)
                    {
                        string json = BuildCurrentElementJson(elem);
                        newParams = ParseDataJson(json);
                    }
                    else
                    {
                        newParams = new Dictionary<string, string>();
                    }
                }
                else if (SecondSnapshot != null)
                {
                    var store2 = new SnapshotStore(SecondSnapshot.FilePath);
                    List<SnapshotRecord> secondRecords = store2.ReadElements();
                    var secRec = secondRecords.FirstOrDefault(r => r.UniqueId == selectedRow.UniqueId);
                    newParams = secRec != null
                        ? ParseDataJson(secRec.DataJson)
                        : new Dictionary<string, string>();
                }
                else
                {
                    newParams = new Dictionary<string, string>();
                }

                var allKeys = new HashSet<string>(oldParams.Keys, StringComparer.Ordinal);
                foreach (string key in newParams.Keys) allKeys.Add(key);

                foreach (string key in allKeys.OrderBy(k => k, StringComparer.Ordinal))
                {
                    oldParams.TryGetValue(key, out string oldVal);
                    newParams.TryGetValue(key, out string newVal);

                    oldVal ??= "";
                    newVal ??= "";

                    string status;
                    if (oldVal == "" && newVal != "") status = "Added";
                    else if (oldVal != "" && newVal == "") status = "Removed";
                    else if (!string.Equals(oldVal, newVal, StringComparison.Ordinal)) status = "Changed";
                    else status = "Unchanged";

                    DiffRows.Add(new ParamDiffRow
                    {
                        ParameterName = key,
                        OldValue = oldVal,
                        NewValue = newVal,
                        Status = status
                    });
                }

                DiffElementHeader = $"Element {selectedRow.ElementId} — {selectedRow.Category} ({selectedRow.ChangeType})";
                HasDiffRows = DiffRows.Count > 0;
                AddLog(LogLevel.Info, $"Diff loaded: {DiffRows.Count} parameters for element {selectedRow.ElementId}.");
            }
            catch (Exception ex)
            {
                AddLog(LogLevel.Error, $"Diff failed: {ex.Message}");
            }
        }

        private static Dictionary<string, string> ParseDataJson(string json)
        {
            var result = new Dictionary<string, string>(StringComparer.Ordinal);
            if (string.IsNullOrEmpty(json)) return result;

            try
            {
                using var doc = JsonDocument.Parse(json);
                foreach (var prop in doc.RootElement.EnumerateObject())
                {
                    result[prop.Name] = prop.Value.ValueKind == JsonValueKind.String
                        ? prop.Value.GetString() ?? ""
                        : prop.Value.ToString();
                }
            }
            catch { /* corrupted json */ }

            return result;
        }

        private string BuildCurrentElementJson(Autodesk.Revit.DB.Element elem)
        {
            var ignoreSet = GetIgnoreSet();
            var rec = ElementSnapper.Snap(elem, ignoreSet);
            return rec?.DataJson ?? "{}";
        }
    }

    /// <summary>
    /// One row in the parameter diff viewer showing old vs new value.
    /// </summary>
    public sealed class ParamDiffRow
    {
        /// <summary>Parameter or field name.</summary>
        public string ParameterName { get; set; }

        /// <summary>Value from the baseline snapshot.</summary>
        public string OldValue { get; set; }

        /// <summary>Value from the current model or second snapshot.</summary>
        public string NewValue { get; set; }

        /// <summary>Change status: Unchanged, Changed, Added, Removed.</summary>
        public string Status { get; set; }
    }
}
