using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using Autodesk.Revit.UI;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Engine;
using Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Models;
using Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Infrastructure.ExternalEvents;
using Revit26_Plugin_Revised.Shared.Models;
using Revit26_Plugin_Revised.Shared.Services;

namespace Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.UI.ViewModels
{
    /// <summary>
    /// Drives the Scope Box From Detail Lines window. Everything shown before Create is pressed
    /// comes from the Revit-free Core, so changing the template or an option re-plans instantly
    /// without going back to Revit.
    /// </summary>
    public partial class ViewModel_ScopeBoxFromDetailLines : ObservableObject
    {
        private const string ToolFolderName = "ScopeBoxFromDetailLines";

        private readonly ExternalEvent _externalEvent;
        private readonly ScopeBoxFromDetailLinesEventHandler _handler;
        private readonly ScopeBoxFromDetailLinesSettings _settings;

        private List<CurveSegment> _picked = new List<CurveSegment>();
        private List<string> _existingNames = new List<string>();

        /// <summary>Owner window, for any secondary dialog raised from here.</summary>
        public System.Windows.Window OwnerWindow { get; set; }

        /// <summary>Log rows shown in the footer panel.</summary>
        public ObservableCollection<LogEntry> LogEntries { get; } = new ObservableCollection<LogEntry>();

        /// <summary>Scope boxes in the model, as templates to copy.</summary>
        public ObservableCollection<ScopeBoxTemplate> Templates { get; } = new ObservableCollection<ScopeBoxTemplate>();

        /// <summary>The planned rows; nothing in the model has changed while these exist.</summary>
        public ObservableCollection<PlannedScopeBox> Rows { get; } = new ObservableCollection<PlannedScopeBox>();

        /// <summary>The picked loop in order, when the pick formed one; used by crop mode.</summary>
        public List<CurveSegment> OrderedLoop { get; private set; }

        /// <summary>Set by the View's Copy-Selected handler just before the command runs.</summary>
        public IList SelectedLogItemsForCopy { get; set; }

        [ObservableProperty] private bool isBusy;
        [ObservableProperty] private double progress;
        [ObservableProperty] private string runSummary = "Pick detail lines to begin.";

        [ObservableProperty] private string activeViewName = "—";
        [ObservableProperty] private string levelName = "—";

        [ObservableProperty] private int pickedCount;
        [ObservableProperty] private int plannedCount;
        [ObservableProperty] private int fittingCount;
        [ObservableProperty] private int blockedCount;
        [ObservableProperty] private int checkedCount;

        /// <summary>Creates the view model and its external event, inside the command's API context.</summary>
        public ViewModel_ScopeBoxFromDetailLines(UIApplication uiApp)
        {
            _settings = SettingsService<ScopeBoxFromDetailLinesSettings>.Load(ToolFolderName);

            namePattern = _settings.NamePattern;
            loopToleranceText = _settings.LoopToleranceMm.ToString(CultureInfo.InvariantCulture);
            mode = _settings.Mode;
            oneBoxPerLine = _settings.OneBoxPerLine;
            allowUndersize = _settings.AllowUndersize;

            Rows.CollectionChanged += (s, e) => RecountRows();

            _handler = new ScopeBoxFromDetailLinesEventHandler(this);
            _externalEvent = ExternalEvent.Create(_handler);

            // Fill the template list as soon as the window opens; the pick comes later.
            RaiseRequest(ScopeBoxRequest.RefreshTemplates);
        }

        // ── Options (each re-plans; none of this touches Revit) ──────────────

        [ObservableProperty] private ScopeBoxTemplate selectedTemplate;
        [ObservableProperty] private string namePattern = "SB-{n}";
        [ObservableProperty] private string loopToleranceText = "5";
        [ObservableProperty] private bool oneBoxPerLine;
        [ObservableProperty] private bool allowUndersize;
        [ObservableProperty] private PlacementMode mode = PlacementMode.PlaceScopeBoxes;

        partial void OnSelectedTemplateChanged(ScopeBoxTemplate value) => Replan();
        partial void OnNamePatternChanged(string value) => Replan();
        partial void OnLoopToleranceTextChanged(string value) => Replan();
        partial void OnOneBoxPerLineChanged(bool value) => Replan();
        partial void OnAllowUndersizeChanged(bool value) => Replan();

        partial void OnModeChanged(PlacementMode value)
        {
            OnPropertyChanged(nameof(IsPlaceMode));
            OnPropertyChanged(nameof(IsCropMode));
            OnPropertyChanged(nameof(ModeHint));
            CreateCommand.NotifyCanExecuteChanged();
        }

        /// <summary>True when the tool places scope boxes (the default mode).</summary>
        public bool IsPlaceMode
        {
            get => Mode == PlacementMode.PlaceScopeBoxes;
            set { if (value) Mode = PlacementMode.PlaceScopeBoxes; }
        }

        /// <summary>True when the tool crops the active view instead of placing a box.</summary>
        public bool IsCropMode
        {
            get => Mode == PlacementMode.CropActiveView;
            set { if (value) Mode = PlacementMode.CropActiveView; }
        }

        /// <summary>Hint text under the mode radios, explaining what the chosen mode does.</summary>
        public string ModeHint => Mode == PlacementMode.CropActiveView
            ? "Crops the active view to the picked loop exactly, at any size or shape. No scope box is created, "
              + "so nothing is shared with other views."
            : "Copies the chosen scope box onto each target. The Revit API cannot create or resize a scope box, "
              + "so the new box carries the template's width and height — the Fit column shows the difference.";

        /// <summary>Loop tolerance in mm, as entered; falls back to 5 mm when the text is not a number.</summary>
        public double LoopToleranceMm =>
            double.TryParse(LoopToleranceText, NumberStyles.Float, CultureInfo.InvariantCulture, out double mm)
            && mm > 0 ? mm : 5.0;

        /// <summary>Header checkbox: true only when every creatable row is ticked.</summary>
        public bool AllChecked
        {
            get => Rows.Count > 0 && Rows.Where(r => r.CanCreate).All(r => r.IsChecked);
            set
            {
                foreach (PlannedScopeBox row in Rows)
                    if (row.CanCreate) row.IsChecked = value;

                OnPropertyChanged();
                RecountRows();
            }
        }

        // ── Commands ─────────────────────────────────────────────────────────

        private bool CanAct => !IsBusy;

        private bool CanCreate => !IsBusy &&
            (Mode == PlacementMode.CropActiveView
                ? OrderedLoop != null && OrderedLoop.Count >= 3
                : CheckedCount > 0);

        /// <summary>Pick detail lines in the active plan view.</summary>
        [RelayCommand(CanExecute = nameof(CanAct))]
        private void PickLines() => RaiseRequest(ScopeBoxRequest.PickLines);

        /// <summary>Re-read the model's scope boxes into the template list.</summary>
        [RelayCommand(CanExecute = nameof(CanAct))]
        private void RefreshTemplates() => RaiseRequest(ScopeBoxRequest.RefreshTemplates);

        /// <summary>Create the ticked rows, or apply the crop in crop mode.</summary>
        [RelayCommand(CanExecute = nameof(CanCreate))]
        private void Create() => RaiseRequest(ScopeBoxRequest.Create);

        /// <summary>Hand over to Revit's own Scope Box command, for drawing a first template.</summary>
        [RelayCommand(CanExecute = nameof(CanAct))]
        private void LaunchRevitScopeBox() => RaiseRequest(ScopeBoxRequest.LaunchRevitScopeBox);

        /// <summary>Tick every creatable row.</summary>
        [RelayCommand]
        private void SelectAllRows() => AllChecked = true;

        /// <summary>Untick every row.</summary>
        [RelayCommand]
        private void ClearRowSelection() => AllChecked = false;

        /// <summary>Copy the whole log to the clipboard.</summary>
        [RelayCommand]
        private void CopyAllLogs()
        {
            string text = string.Join(Environment.NewLine, LogEntries.Select(e => e.ToString()));
            if (string.IsNullOrEmpty(text)) return;
            try { System.Windows.Clipboard.SetText(text); } catch { /* clipboard busy */ }
        }

        /// <summary>Copy the selected log rows to the clipboard.</summary>
        [RelayCommand]
        private void CopySelectedLogs()
        {
            if (SelectedLogItemsForCopy == null || SelectedLogItemsForCopy.Count == 0) return;

            string text = string.Join(Environment.NewLine,
                SelectedLogItemsForCopy.Cast<LogEntry>().Select(e => e.ToString()));
            if (string.IsNullOrEmpty(text)) return;
            try { System.Windows.Clipboard.SetText(text); } catch { /* clipboard busy */ }
        }

        private void RaiseRequest(ScopeBoxRequest request)
        {
            IsBusy = true;
            _handler.PendingRequest = request;
            _externalEvent.Raise();
        }

        // ── Called back from the handler (Revit thread) ───────────────────────

        /// <summary>Adds a log row.</summary>
        public void Log(LogLevel level, string message) => LogEntries.Add(new LogEntry(level, message));

        /// <summary>Replaces the template list, keeping the last-used template selected if it is still there.</summary>
        public void SetTemplates(List<ScopeBoxTemplate> templates, List<string> existingNames)
        {
            _existingNames = existingNames ?? new List<string>();

            string wanted = SelectedTemplate?.Name ?? _settings.TemplateName;

            Templates.Clear();
            foreach (ScopeBoxTemplate template in templates) Templates.Add(template);

            SelectedTemplate = Templates.FirstOrDefault(t =>
                                   string.Equals(t.Name, wanted, StringComparison.OrdinalIgnoreCase))
                               ?? Templates.FirstOrDefault();

            Replan();
        }

        /// <summary>Takes the picked lines and plans from them.</summary>
        public void SetPicked(List<CurveSegment> segments, string viewName, string levelName)
        {
            _picked = segments ?? new List<CurveSegment>();
            ActiveViewName = string.IsNullOrEmpty(viewName) ? "—" : viewName;
            LevelName = string.IsNullOrEmpty(levelName) ? "—" : levelName;
            PickedCount = _picked.Count;
            Replan();
        }

        /// <summary>Re-runs the planner against the current options. Pure Core — no Revit call.</summary>
        public void Replan()
        {
            Rows.Clear();
            OrderedLoop = null;

            if (_picked.Count == 0)
            {
                PlannedCount = 0;
                FittingCount = 0;
                BlockedCount = 0;
                RecountRows();
                return;
            }

            var options = new PlanOptions
            {
                LoopToleranceFeet = Units.ToFeet(LoopToleranceMm),
                OneBoxPerLine = OneBoxPerLine,
                NamePattern = NamePattern,
                LevelName = LevelName == "—" ? string.Empty : LevelName,
                ViewName = ActiveViewName == "—" ? string.Empty : ActiveViewName,
                ExistingNames = _existingNames,
                AllowUndersize = AllowUndersize
            };

            PlanResult plan = ScopeBoxPlacementEngine.Plan(_picked, SelectedTemplate, options);
            OrderedLoop = plan.OrderedLoop;

            foreach (string message in plan.Messages)
                Log(LogLevel.Info, message);

            if (!plan.Success)
            {
                Log(LogLevel.Error, plan.Error);
                RunSummary = plan.Error;
                RecountRows();
                return;
            }

            foreach (PlannedScopeBox row in plan.Rows)
            {
                row.PropertyChanged += OnRowPropertyChanged;
                Rows.Add(row);
            }

            PlannedCount = Rows.Count;
            FittingCount = Rows.Count(r => r.Fit != null && r.Fit.Fits);
            BlockedCount = Rows.Count(r => !r.CanCreate);
            RunSummary = $"{PlannedCount} box(es) planned — nothing created yet.";
            RecountRows();
        }

        /// <summary>The rows the user ticked that are free of blockers.</summary>
        public List<PlannedScopeBox> CheckedCreatableRows() =>
            Rows.Where(r => r.IsChecked && r.CanCreate).ToList();

        /// <summary>Shows what a Create run did and re-reads the model's names so the next plan stays unique.</summary>
        public void ApplyCreationResult(CreationResult result)
        {
            if (result == null) return;

            RunSummary = result.Summary;

            if (!string.IsNullOrEmpty(result.Error))
            {
                Log(LogLevel.Error, result.Error);
                return;
            }

            foreach (string skipped in result.Skipped)
                Log(LogLevel.Warning, $"Skipped — {skipped}");

            Log(result.Failed.Count > 0 ? LogLevel.Warning : LogLevel.Success, result.Summary);

            foreach (string name in result.Created)
                if (!_existingNames.Contains(name)) _existingNames.Add(name);
        }

        private void OnRowPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(PlannedScopeBox.IsChecked)) RecountRows();
        }

        private void RecountRows()
        {
            CheckedCount = Rows.Count(r => r.IsChecked && r.CanCreate);
            OnPropertyChanged(nameof(AllChecked));
            CreateCommand.NotifyCanExecuteChanged();
        }

        /// <summary>Saves the current options; called from the window's Closing handler.</summary>
        public void PersistSettings()
        {
            _settings.TemplateName = SelectedTemplate?.Name ?? string.Empty;
            _settings.NamePattern = NamePattern;
            _settings.LoopToleranceMm = LoopToleranceMm;
            _settings.Mode = Mode;
            _settings.OneBoxPerLine = OneBoxPerLine;
            _settings.AllowUndersize = AllowUndersize;

            SettingsService<ScopeBoxFromDetailLinesSettings>.Save(ToolFolderName, _settings);
        }
    }
}
