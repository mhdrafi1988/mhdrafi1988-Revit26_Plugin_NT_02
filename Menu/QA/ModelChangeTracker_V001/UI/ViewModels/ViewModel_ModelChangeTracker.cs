using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Data;
using System.Windows.Threading;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Revit26_Plugin_Revised.ModelChangeTracker.V001.Core;
using Revit26_Plugin_Revised.ModelChangeTracker.V001.Infrastructure;
using Revit26_Plugin_Revised.Shared.Models;
using Revit26_Plugin_Revised.Shared.Services;
using Revit26_Plugin_Revised.Shared.ViewModels;
using MctChangeType = Revit26_Plugin_Revised.ModelChangeTracker.V001.Core.ChangeType;

namespace Revit26_Plugin_Revised.ModelChangeTracker.V001
{
    /// <summary>
    /// Main view model for the Model Change Tracker window.
    /// </summary>
    public partial class ViewModel_ModelChangeTracker : ToolViewModelBase, IDisposable
    {
        private readonly UIApplication _uiApp;
        private readonly UIDocument _uiDoc;
        private readonly Document _doc;
        private readonly Dispatcher _dispatcher;
        private readonly string _snapshotFolder;
        private readonly string _settingsPath;
        private readonly RevitActionHandler _actionHandler;
        private readonly ExternalEvent _externalEvent;
        private bool _colorViewActive;
        private volatile bool _disposed;

        // ── Version ──────────────────────────────────────────────────────────
        public string VersionText => ToolCatalog.ModelChangeTracker.Title;

        // ── Metrics ──────────────────────────────────────────────────────────
        [ObservableProperty] private int _metricsTotal;
        [ObservableProperty] private int _metricsUnchanged;
        [ObservableProperty] private int _metricsModified;
        [ObservableProperty] private int _metricsAdded;
        [ObservableProperty] private int _metricsDeleted;

        // ── Scope ────────────────────────────────────────────────────────────
        [ObservableProperty] private bool _isScopeSheets = true;
        [ObservableProperty] private bool _isScope3DView;
        [ObservableProperty] private bool _isScopeCategories;

        public ObservableCollection<string> SheetSets { get; } = new();
        [ObservableProperty] private string _selectedSheetSet;
        [ObservableProperty] private string _sheetsSummary;

        public ObservableCollection<string> Views3D { get; } = new();
        [ObservableProperty] private string _selectedView3D;

        public ObservableCollection<CategoryItem> CategoryItems { get; } = new();

        // ── Element class filters ────────────────────────────────────────────
        [ObservableProperty] private bool _filterModel = true;
        [ObservableProperty] private bool _filterAnnotation = true;
        [ObservableProperty] private bool _filterDatum = true;
        [ObservableProperty] private bool _filterSheet = true;

        // ── Snapshots ────────────────────────────────────────────────────────
        public ObservableCollection<SnapshotInfo> Snapshots { get; } = new();
        [ObservableProperty] private SnapshotInfo _selectedSnapshot;
        [ObservableProperty] private string _snapshotDisplayName;
        [ObservableProperty] private string _snapshotNotes;

        // ── Ignore list ──────────────────────────────────────────────────────
        public ObservableCollection<string> IgnoreList { get; } = new();
        [ObservableProperty] private string _newIgnoreParam;

        // ── Compare ──────────────────────────────────────────────────────────
        [ObservableProperty] private bool _compareVsCurrent = true;
        [ObservableProperty] private bool _compareVsSnapshot;
        [ObservableProperty] private SnapshotInfo _snapshotA;
        [ObservableProperty] private SnapshotInfo _secondSnapshot;
        [ObservableProperty] private string _syncAgeText;
        [ObservableProperty] private string _compareTargetText;
        private bool _syncingCompareMode;

        // ── Results ──────────────────────────────────────────────────────────
        public ObservableCollection<ChangeRow> Results { get; } = new();
        public ICollectionView FilteredResults { get; }
        [ObservableProperty] private string _filterText;
        [ObservableProperty] private bool _hasResults;
        [ObservableProperty] private bool _hasSelectedChanges;
        [ObservableProperty] private string _acceptNote;

        /// <summary>
        /// Creates the view model. Must be called inside a Revit API context.
        /// </summary>
        public ViewModel_ModelChangeTracker(UIApplication uiApp)
        {
            _uiApp = uiApp ?? throw new ArgumentNullException(nameof(uiApp));
            _uiDoc = uiApp.ActiveUIDocument;
            _doc = _uiDoc.Document;
            _dispatcher = Dispatcher.CurrentDispatcher;

            _actionHandler = new RevitActionHandler();
            _externalEvent = ExternalEvent.Create(_actionHandler);

            string modelGuid = GetModelGuid();

            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string root = Path.Combine(appData, "Revit26_Plugin_Revised", "ModelChangeTracker");
            _snapshotFolder = Path.Combine(root, "Snapshots", modelGuid);
            _settingsPath = Path.Combine(root, "settings.json");

            FilteredResults = CollectionViewSource.GetDefaultView(Results);
            FilteredResults.Filter = FilterResultRow;

            LoadSettings();
            PopulateScopeOptions();
            RefreshSnapshots();
            UpdateSyncAge();
        }

        partial void OnFilterTextChanged(string value) => FilteredResults.Refresh();

        /// <summary>Keeps the two compare-mode flags mutually exclusive when set from code.</summary>
        partial void OnCompareVsCurrentChanged(bool value)
        {
            if (_syncingCompareMode) return;
            _syncingCompareMode = true;
            try { CompareVsSnapshot = !value; }
            finally { _syncingCompareMode = false; }
        }

        /// <summary>
        /// Keeps the two compare-mode flags mutually exclusive, and preselects a sensible
        /// A/B pair (newest snapshot as B, the one before it as A) the first time the user
        /// switches to snapshot-vs-snapshot mode.
        /// </summary>
        partial void OnCompareVsSnapshotChanged(bool value)
        {
            if (!_syncingCompareMode)
            {
                _syncingCompareMode = true;
                try { CompareVsCurrent = !value; }
                finally { _syncingCompareMode = false; }
            }

            if (!value) return;

            // Snapshots are listed newest first.
            if (SecondSnapshot == null && Snapshots.Count > 0) SecondSnapshot = Snapshots[0];
            if (SnapshotA == null && Snapshots.Count > 1) SnapshotA = Snapshots[1];
        }

        partial void OnSelectedSheetSetChanged(string value) => UpdateSheetsSummary();

        // ── Ignore list commands ─────────────────────────────────────────────

        [RelayCommand]
        private void AddIgnore()
        {
            if (string.IsNullOrWhiteSpace(NewIgnoreParam)) return;
            string param = NewIgnoreParam.Trim();
            if (!IgnoreList.Contains(param))
            {
                IgnoreList.Add(param);
                SaveSettings();
            }
            NewIgnoreParam = string.Empty;
        }

        [RelayCommand]
        private void RemoveIgnore(string param)
        {
            if (IgnoreList.Remove(param))
                SaveSettings();
        }

        // ── Close / Reset ────────────────────────────────────────────────────

        [RelayCommand]
        private void Close()
        {
            OwnerWindow?.Close();
        }

        [RelayCommand]
        private void Reset()
        {
            Results.Clear();
            HasResults = false;
            HasSelectedChanges = false;
            MetricsTotal = 0;
            MetricsUnchanged = 0;
            MetricsModified = 0;
            MetricsAdded = 0;
            MetricsDeleted = 0;
            SummaryText = string.Empty;
            CompareTargetText = string.Empty;
            LogEntries.Clear();
            if (_colorViewActive) RemoveColorView();
        }

        // ── Helpers ──────────────────────────────────────────────────────────

        internal HashSet<string> GetEnabledClasses()
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            if (FilterModel) set.Add("Model");
            if (FilterAnnotation) set.Add("Annotation");
            if (FilterDatum) set.Add("Datum");
            if (FilterSheet) set.Add("Sheet");
            return set;
        }

        internal IReadOnlySet<string> GetIgnoreSet()
        {
            return new HashSet<string>(IgnoreList, StringComparer.OrdinalIgnoreCase);
        }

        internal void RunOnRevitThread(Action action)
        {
            _actionHandler.Enqueue(action);
            _externalEvent.Raise();
        }

        private bool FilterResultRow(object obj)
        {
            if (obj is not ChangeRow row) return false;
            if (string.IsNullOrWhiteSpace(FilterText)) return true;

            string filter = FilterText.Trim();
            return (row.Category?.Contains(filter, StringComparison.OrdinalIgnoreCase) == true)
                || (row.ParameterName?.Contains(filter, StringComparison.OrdinalIgnoreCase) == true)
                || (row.ChangedBy?.Contains(filter, StringComparison.OrdinalIgnoreCase) == true)
                || (row.ChangeType.ToString().Contains(filter, StringComparison.OrdinalIgnoreCase))
                || (row.ElementId.ToString().Contains(filter, StringComparison.OrdinalIgnoreCase))
                || (row.OldValue?.Contains(filter, StringComparison.OrdinalIgnoreCase) == true)
                || (row.NewValue?.Contains(filter, StringComparison.OrdinalIgnoreCase) == true);
        }

        private void PopulateScopeOptions()
        {
            // Sheet sets
            SheetSets.Clear();
            SheetSets.Add("(All Sheets)");

            var sheets = new FilteredElementCollector(_doc)
                .OfClass(typeof(ViewSheet))
                .Cast<ViewSheet>()
                .ToList();

            var setNames = sheets
                .SelectMany(s =>
                {
                    var param = s.LookupParameter("Sheet Issue Date");
                    return param != null ? new[] { param.AsString() } : Array.Empty<string>();
                })
                .Where(n => !string.IsNullOrEmpty(n))
                .Distinct()
                .OrderBy(n => n);

            foreach (string name in setNames) SheetSets.Add(name);
            SelectedSheetSet = "(All Sheets)";
            SheetsSummary = $"{sheets.Count} sheets in model";

            // 3D views
            Views3D.Clear();
            var views3d = new FilteredElementCollector(_doc)
                .OfClass(typeof(View3D))
                .Cast<View3D>()
                .Where(v => !v.IsTemplate)
                .OrderBy(v => v.Name);

            foreach (var v in views3d) Views3D.Add(v.Name);
            if (Views3D.Count > 0) SelectedView3D = Views3D[0];

            // Categories
            CategoryItems.Clear();
            var cats = ScopeCollector.GetModelCategories(_doc);
            foreach (var (_, name) in cats)
                CategoryItems.Add(new CategoryItem { Name = name, IsSelected = true });
        }

        private void UpdateSheetsSummary()
        {
            var sheets = new FilteredElementCollector(_doc)
                .OfClass(typeof(ViewSheet))
                .Cast<ViewSheet>()
                .ToList();

            SheetsSummary = SelectedSheetSet == "(All Sheets)"
                ? $"{sheets.Count} sheets in model"
                : $"Sheet set: {SelectedSheetSet}";
        }

        internal void UpdateSyncAge()
        {
            var elapsed = SyncStalenessChecker.GetTimeSinceLastSync(_doc);
            string formatted = SyncStalenessChecker.FormatStaleness(elapsed);
            SyncAgeText = formatted != null ? $"Last sync: {formatted}" : "";
        }

        internal void UpdateMetrics()
        {
            MetricsModified = Results.Count(r => r.ChangeType == MctChangeType.Modified);
            MetricsAdded = Results.Count(r => r.ChangeType == MctChangeType.Added);
            MetricsDeleted = Results.Count(r => r.ChangeType == MctChangeType.Deleted);
            HasResults = Results.Count > 0;
            HasSelectedChanges = Results.Any(r => r.IsSelected);
        }

        private void RemoveColorView()
        {
            if (!_colorViewActive) return;
            RunOnRevitThread(() =>
            {
                try
                {
                    ColorViewOverlay.Remove(_doc, _doc.ActiveView, Results.ToList());
                    _colorViewActive = false;
                }
                catch { /* best effort */ }
            });
        }

        // ── Settings persistence ─────────────────────────────────────────────

        private void LoadSettings()
        {
            try
            {
                if (!File.Exists(_settingsPath)) return;
                string json = File.ReadAllText(_settingsPath);
                var settings = JsonSerializer.Deserialize<SettingsDto>(json);
                if (settings?.IgnoreList != null)
                {
                    foreach (string p in settings.IgnoreList)
                        IgnoreList.Add(p);
                }
            }
            catch { /* use defaults */ }
        }

        private void SaveSettings()
        {
            try
            {
                string dir = Path.GetDirectoryName(_settingsPath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

                var settings = new SettingsDto { IgnoreList = IgnoreList.ToList() };
                string json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(_settingsPath, json);
            }
            catch { /* non-critical */ }
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            if (_colorViewActive)
            {
                _actionHandler.Enqueue(() =>
                {
                    try
                    {
                        ColorViewOverlay.Remove(_doc, _doc.ActiveView, Results.ToList());
                        _colorViewActive = false;
                    }
                    catch { /* best effort */ }
                    finally
                    {
                        _externalEvent?.Dispose();
                    }
                });
                _externalEvent.Raise();
            }
            else
            {
                _externalEvent?.Dispose();
            }
        }

        // ── Helper types ─────────────────────────────────────────────────────

        private sealed class SettingsDto
        {
            public List<string> IgnoreList { get; set; }
        }

        /// <summary>
        /// IExternalEventHandler that drains a queue of actions on the Revit thread.
        /// </summary>
        private sealed class RevitActionHandler : IExternalEventHandler
        {
            private readonly ConcurrentQueue<Action> _queue = new();

            public void Enqueue(Action action)
            {
                _queue.Enqueue(action);
            }

            public void Execute(UIApplication app)
            {
                while (_queue.TryDequeue(out Action action))
                    action?.Invoke();
            }

            public string GetName() => "MCT Action Handler";
        }
    }

    /// <summary>
    /// Represents a category item in the category scope list.
    /// </summary>
    public sealed partial class CategoryItem : ObservableObject
    {
        /// <summary>Category display name.</summary>
        public string Name { get; set; }

        /// <summary>Whether the category is selected for snapshotting.</summary>
        [ObservableProperty] private bool _isSelected;
    }
}
