using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Revit26_Plugin_Revised.RoofIsolated3DViews.V001.Core.Models;
using Revit26_Plugin_Revised.RoofIsolated3DViews.V001.Core.Services;
using Revit26_Plugin_Revised.RoofIsolated3DViews.V001.Infrastructure.ExternalEvents;
using Revit26_Plugin_Revised.IsolatedSection.V001.Core.Models;
using Revit26_Plugin_Revised.Shared.Models;
using Revit26_Plugin_Revised.Shared.Services;

namespace Revit26_Plugin_Revised.RoofIsolated3DViews.V001.UI.ViewModels
{
    /// <summary>
    /// Window state for Roof Isolated 3D Views. No Revit API types —
    /// work is delegated to the handler via ExternalEvent.
    /// </summary>
    public partial class ViewModel_RoofIsolated3DViews : ObservableObject
    {
        private readonly Dispatcher _dispatcher;
        private readonly int _ignoredCount;

        public ViewModel_RoofIsolated3DViews(
            IReadOnlyList<RoofRow> rows,
            IReadOnlyList<(long id, string name)> viewTypes,
            IReadOnlyList<(long id, string name)> templates,
            int ignoredCount)
        {
            _dispatcher = Dispatcher.CurrentDispatcher;
            _ignoredCount = ignoredCount;

            RoofIsolated3DViewsEventManager.Init();
            if (RoofIsolated3DViewsEventManager.Handler != null)
            {
                RoofIsolated3DViewsEventManager.Handler.OnCompleted = OnRunCompleted;
                RoofIsolated3DViewsEventManager.Handler.OnProgress = OnProgress;
            }

            Roofs = new ObservableCollection<RoofRow>(rows);
            ViewTypes = new ObservableCollection<NamedId>(viewTypes.Select(t => new NamedId(t.id, t.name)));
            Templates = new ObservableCollection<NamedId>(templates.Select(t => new NamedId(t.id, t.name)));

            SelectedViewType = ViewTypes.FirstOrDefault();
            SelectedTemplate = Templates.FirstOrDefault();

            RoofIsolated3DViewsSettings settings = SettingsService.Load(out string? loadWarning);
            MarginText = settings.MarginMm.ToString("0.##", CultureInfo.CurrentCulture);
            AlignToLongestEdge = settings.AlignToLongestEdge;
            NamePattern = settings.NamePattern;
            OpenLastView = settings.OpenLastView;
            SelectedDetailLevel = settings.DetailLevel;
            SelectedVisualStyle = settings.VisualStyle;

            if (settings.ViewTypeId >= 0)
            {
                var match = ViewTypes.FirstOrDefault(t => t.Id == settings.ViewTypeId);
                if (match != null) SelectedViewType = match;
            }
            if (settings.TemplateId >= 0)
            {
                var match = Templates.FirstOrDefault(t => t.Id == settings.TemplateId);
                if (match != null) SelectedTemplate = match;
            }

            RoofCountText = rows.Count.ToString(CultureInfo.CurrentCulture);
            UpdatePreviews();

            AddLog(LogLevel.Info, $"Tool opened — {ToolCatalog.RoofIsolated3DViews.Title}");
            AddLog(LogLevel.Info, $"Roofs selected: {rows.Count}");
            if (ignoredCount > 0)
                AddLog(LogLevel.Warning, $"{ignoredCount} non-roof element(s) in the selection were ignored");
            if (loadWarning != null)
                AddLog(LogLevel.Warning, loadWarning);
        }

        // --- Bindable data ---
        public string Title => ToolCatalog.RoofIsolated3DViews.Title;
        public ObservableCollection<RoofRow> Roofs { get; }
        public ObservableCollection<NamedId> ViewTypes { get; }
        public ObservableCollection<NamedId> Templates { get; }
        public ObservableCollection<LogEntry> Log { get; } = new();

        [ObservableProperty] private string _roofCountText = "0";
        [ObservableProperty] private string _viewsCreatedText = "0";
        [ObservableProperty] private string _skippedText = "0";
        [ObservableProperty] private string _durationText = "—";

        [ObservableProperty] private string _marginText = Defaults.DefaultMarginMm.ToString(CultureInfo.CurrentCulture);
        [ObservableProperty] private bool _alignToLongestEdge = true;
        [ObservableProperty] private string _namePattern = Defaults.DefaultNamePattern;
        [ObservableProperty] private NamedId? _selectedViewType;
        [ObservableProperty] private NamedId? _selectedTemplate;
        [ObservableProperty] private int _selectedDetailLevel = 2;
        [ObservableProperty] private int _selectedVisualStyle;
        [ObservableProperty] private bool _openLastView = true;

        [ObservableProperty] private bool _isBusy;
        [ObservableProperty] private double _progress;
        [ObservableProperty] private string _summaryText = string.Empty;
        [ObservableProperty] private bool _allIncluded = true;

        // --- Detail level / visual style items ---
        public string[] DetailLevels { get; } = { "Coarse", "Medium", "Fine" };
        public string[] VisualStyles { get; } = { "Shading", "Hidden Line", "Consistent Colors", "Realistic" };

        // --- Partial property change handlers ---
        partial void OnNamePatternChanged(string value) => UpdatePreviews();
        partial void OnAllIncludedChanged(bool value)
        {
            foreach (var r in Roofs) r.Include = value;
            UpdatePreviews();
        }

        // --- Commands ---
        [RelayCommand(CanExecute = nameof(CanRun))]
        private void Run()
        {
            if (!double.TryParse(MarginText, NumberStyles.Any, CultureInfo.CurrentCulture, out double marginMm) || marginMm < 0)
            {
                AddLog(LogLevel.Error, "Margin must be a non-negative number.");
                return;
            }

            var included = Roofs.Where(r => r.Include).ToList();
            if (included.Count == 0)
            {
                AddLog(LogLevel.Warning, "No roofs are included. Check at least one row.");
                return;
            }

            SaveSettings(marginMm);

            var request = new CreateViewRequest
            {
                Roofs = included,
                MarginMm = marginMm,
                AlignToLongestEdge = AlignToLongestEdge,
                NamePattern = NamePattern,
                ViewTypeId = SelectedViewType?.Id ?? -1,
                TemplateId = SelectedTemplate?.Id ?? -1,
                DetailLevel = SelectedDetailLevel,
                VisualStyle = SelectedVisualStyle,
                OpenLastView = OpenLastView,
            };

            if (!RoofIsolated3DViewsEventManager.TryRaise(request, out string status))
            {
                AddLog(LogLevel.Error, $"Revit refused the request: {status}");
                return;
            }

            IsBusy = true;
            Progress = 0;
            SummaryText = "Creating views...";
            foreach (var r in Roofs) r.Status = string.Empty;
            AddLog(LogLevel.Info, $"Run started — {included.Count} roof(s)");
            RunCommand.NotifyCanExecuteChanged();
        }

        private bool CanRun() => !IsBusy;

        [RelayCommand]
        private void Reset()
        {
            MarginText = Defaults.DefaultMarginMm.ToString(CultureInfo.CurrentCulture);
            AlignToLongestEdge = true;
            NamePattern = Defaults.DefaultNamePattern;
            SelectedDetailLevel = 2;
            SelectedVisualStyle = 0;
            OpenLastView = true;
            SelectedViewType = ViewTypes.FirstOrDefault();
            SelectedTemplate = Templates.FirstOrDefault();
            AllIncluded = true;
            foreach (var r in Roofs) { r.Include = true; r.Status = string.Empty; }
            UpdatePreviews();
            AddLog(LogLevel.Info, "Settings reset to defaults");
        }

        [RelayCommand]
        private void CopyLog()
        {
            string text = string.Join(Environment.NewLine, Log.Select(l => $"[{l.Time:HH:mm:ss}] [{l.Level}] {l.Message}"));
            try { Clipboard.SetText(text); AddLog(LogLevel.Info, "Log copied to clipboard"); }
            catch { AddLog(LogLevel.Warning, "Could not copy to clipboard"); }
        }

        [RelayCommand]
        private void ClearLog()
        {
            Log.Clear();
            AddLog(LogLevel.Info, "Log cleared");
        }

        // --- Callbacks from handler ---
        private void OnProgress(int current, int total, string message)
        {
            PostToUi(() =>
            {
                Progress = total > 0 ? (double)current / total * 100 : 0;
                SummaryText = $"{current}/{total}: {message}";
            });
        }

        private void OnRunCompleted(CreateViewResult result)
        {
            PostToUi(() =>
            {
                IsBusy = false;
                ViewsCreatedText = result.Created.ToString(CultureInfo.CurrentCulture);
                SkippedText = (result.Skipped + result.Failed).ToString(CultureInfo.CurrentCulture);
                DurationText = result.Duration.TotalSeconds < 60
                    ? $"{result.Duration.TotalSeconds:F1}s"
                    : $"{result.Duration.Minutes}m {result.Duration.Seconds}s";
                Progress = 100;
                SummaryText = $"Done — {result.Created} created, {result.Skipped} skipped, {result.Failed} failed";

                foreach (var outcome in result.Outcomes)
                {
                    var row = Roofs.FirstOrDefault(r => r.ElementId == outcome.ElementId);
                    if (row != null)
                        row.Status = outcome.Success ? $"OK — {outcome.ViewName}" : $"Failed — {outcome.Error}";
                }

                AddLog(LogLevel.Info, $"Run complete — {result.Created} views created in {DurationText}");
                if (result.Skipped > 0) AddLog(LogLevel.Warning, $"{result.Skipped} roof(s) skipped");
                if (result.Failed > 0) AddLog(LogLevel.Error, $"{result.Failed} roof(s) failed");

                RunCommand.NotifyCanExecuteChanged();
            });
        }

        // --- Helpers ---
        private void UpdatePreviews()
        {
            int idx = 0;
            foreach (var r in Roofs)
            {
                if (!r.Include) { r.PreviewName = "—"; continue; }
                idx++;
                r.PreviewName = ViewNameBuilder.Build(
                    NamePattern, r.RoofTypeName, r.RoofFamilyName, r.LevelName,
                    r.ElementId, idx, DateTime.Now);
            }
        }

        private void SaveSettings(double marginMm)
        {
            var s = new RoofIsolated3DViewsSettings
            {
                MarginMm = marginMm,
                AlignToLongestEdge = AlignToLongestEdge,
                NamePattern = NamePattern,
                ViewTypeId = SelectedViewType?.Id ?? -1,
                TemplateId = SelectedTemplate?.Id ?? -1,
                DetailLevel = SelectedDetailLevel,
                VisualStyle = SelectedVisualStyle,
                OpenLastView = OpenLastView,
            };
            SettingsService.Save(s, out string? warning);
            if (warning != null) AddLog(LogLevel.Warning, warning);
        }

        private void AddLog(LogLevel level, string message)
        {
            Log.Add(new LogEntry(level, message));
        }

        private void PostToUi(Action action)
        {
            if (_dispatcher.CheckAccess()) action();
            else _dispatcher.BeginInvoke(action);
        }

        /// <summary>Called by the window's Closing handler.</summary>
        public void OnWindowClosing() { }
    }
}
