using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Revit26_Plugin_Revised.SheetTextReplace.V001.Core.Models;
using Revit26_Plugin_Revised.Shared.Models;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Data;

namespace Revit26_Plugin_Revised.SheetTextReplace.V001.UI.ViewModels
{
    /// <summary>
    /// The advanced side of the preview grid (tool 1.5.0): the filter box and status chips, grouping by
    /// view, the optional columns, sorting, the bulk tick commands for the selected rows and the two
    /// export commands. The rows themselves are built in the main part of the class; this part only
    /// decides which of them the grid shows, in what order and under which header.
    /// </summary>
    public partial class SheetTextReplaceViewModel
    {
        /// <summary>Filter key of the chip that shows every row.</summary>
        public const string FilterAll = "All";

        private ListCollectionView _rowsView;
        private bool _gridSuspend;

        /// <summary>
        /// The rows the grid shows: <see cref="Rows"/> through the filter box, the status chip, the
        /// sorted column and the grouping. Never null once the window is built.
        /// </summary>
        public ICollectionView RowsView => _rowsView;

        /// <summary>Builds the grid's view over <see cref="Rows"/>. Called first in the constructor.</summary>
        private void InitGrid()
        {
            _rowsView = new ListCollectionView(Rows) { Filter = FilterRow };
            foreach (var option in BuildFilterOptions())
                StatusFilters.Add(option);
            StatusFilter = StatusFilters[0];
        }

        // ── Filter box ──────────────────────────────────────────────────────

        /// <summary>Text typed in the grid's filter box: matches the view, both texts and the status.</summary>
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasRowFilter))]
        private string rowFilterText = string.Empty;

        /// <summary>True when the filter box or the status chip hides rows.</summary>
        public bool HasRowFilter => !string.IsNullOrWhiteSpace(RowFilterText) || StatusFilter?.Key != FilterAll;

        partial void OnRowFilterTextChanged(string value) => RefreshGridView();

        /// <summary>Empties the filter box and goes back to the All chip.</summary>
        [RelayCommand]
        private void ClearRowFilter()
        {
            _gridSuspend = true;
            try
            {
                RowFilterText = string.Empty;
                StatusFilter = StatusFilters.First(o => o.Key == FilterAll);
            }
            finally
            {
                _gridSuspend = false;
            }
            RefreshGridView();
        }

        // ── Status chips ────────────────────────────────────────────────────

        /// <summary>The status chips above the grid, with their counts. Which are shown depends on the phase.</summary>
        public ObservableCollection<RowFilterOption> StatusFilters { get; } = new();

        /// <summary>The chip in use; null is read as All.</summary>
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasRowFilter))]
        private RowFilterOption statusFilter;

        partial void OnStatusFilterChanged(RowFilterOption value) => RefreshGridView();

        private static IEnumerable<RowFilterOption> BuildFilterOptions() => new[]
        {
            new RowFilterOption(FilterAll, "All", "Every matching note.", _ => true, both: true),
            new RowFilterOption("WillChange", "Will change", "Ticked rows that Apply will change.",
                r => r.Status is RowStatus.WillChange or RowStatus.WillChangeShared, before: true),
            new RowFilterOption("Excluded", "Excluded", "Rows you unticked.",
                r => r.Status == RowStatus.Excluded, before: true),
            new RowFilterOption("Blocked", "Cannot change", "Rows that cannot change: owned by another user, in a group, read-only, or no change.",
                r => r.Status == RowStatus.Blocked, before: true),
            new RowFilterOption("Changed", "Changed", "Notes the last Apply changed.",
                r => r.Status == RowStatus.Changed, after: true),
            new RowFilterOption("Skipped", "Skipped", "Notes the last Apply left as they were.",
                r => r.Status == RowStatus.Skipped, after: true),
            new RowFilterOption("Failed", "Failed", "Notes Revit refused to change.",
                r => r.Status == RowStatus.Failed, after: true)
        };

        private bool FilterRow(object item)
        {
            if (item is not PreviewRowViewModel row) return false;

            var chip = StatusFilter;
            if (chip != null && !chip.Matches(row)) return false;

            string q = (RowFilterText ?? string.Empty).Trim();
            return q.Length == 0 || row.FilterText.Contains(q, StringComparison.OrdinalIgnoreCase);
        }

        // ── Grouping ────────────────────────────────────────────────────────

        /// <summary>Rows grouped under a header per view, each header with its own tick box.</summary>
        [ObservableProperty] private bool groupByView;

        partial void OnGroupByViewChanged(bool value)
        {
            ApplyGrouping();
            SaveSettings();
            AddLog(LogLevel.Info, value
                ? "Preview grouped by view. Each header ticks or unticks that view's rows."
                : "Preview grouping off.");
        }

        private void ApplyGrouping()
        {
            if (_rowsView == null) return;
            using (_rowsView.DeferRefresh())
            {
                _rowsView.GroupDescriptions.Clear();
                if (GroupByView)
                    _rowsView.GroupDescriptions.Add(new PropertyGroupDescription(nameof(PreviewRowViewModel.GroupKey)));
            }
        }

        /// <summary>Ticks every changeable row of a group header, or unticks them when all are ticked.</summary>
        [RelayCommand]
        private void ToggleGroup(object group)
        {
            if (group is not CollectionViewGroup cvg || IsAfterPhase) return;
            var rows = cvg.Items.OfType<PreviewRowViewModel>().Where(r => r.IsEditable).ToList();
            if (rows.Count == 0) return;
            SetIncluded(rows, !rows.All(r => r.IsIncluded));
        }

        // ── Optional columns ────────────────────────────────────────────────

        /// <summary>The "Matches" column is shown (how many times the find text occurs in the note).</summary>
        [ObservableProperty] private bool showMatchesColumn;

        /// <summary>The "Size" column is shown (lines and characters of the note).</summary>
        [ObservableProperty] private bool showSizeColumn;

        /// <summary>The "Note id" column is shown (the TextNote's element id).</summary>
        [ObservableProperty] private bool showIdColumn;

        /// <summary>Every row one line high, for scanning many matches at once.</summary>
        [ObservableProperty] private bool compactRows;

        partial void OnShowMatchesColumnChanged(bool value) => SaveSettings();

        partial void OnShowSizeColumnChanged(bool value) => SaveSettings();

        partial void OnShowIdColumnChanged(bool value) => SaveSettings();

        partial void OnCompactRowsChanged(bool value) => SaveSettings();

        /// <summary>"Columns (2) ▾" — how many optional columns are on.</summary>
        public string ColumnsButtonText
        {
            get
            {
                int on = (ShowMatchesColumn ? 1 : 0) + (ShowSizeColumn ? 1 : 0) + (ShowIdColumn ? 1 : 0);
                return on == 0 ? "Columns ▾" : $"Columns ({on}) ▾";
            }
        }

        // ── Sorting ─────────────────────────────────────────────────────────

        /// <summary>Sort member path of the sorted column, or null when the rows are in the read order.</summary>
        public string SortColumn { get; private set; }

        /// <summary>True when <see cref="SortColumn"/> is sorted Z→A.</summary>
        public bool SortDescending { get; private set; }

        /// <summary>
        /// Records the sort the grid applied, so it is restored next time the window opens. Called from
        /// the window after the DataGrid sorted itself; it does not sort anything on its own.
        /// </summary>
        public void RememberSort(string member, bool descending)
        {
            SortColumn = string.IsNullOrEmpty(member) ? null : member;
            SortDescending = descending;
            OnPropertyChanged(nameof(SortText));
            SaveSettings();
        }

        /// <summary>Sorts <see cref="RowsView"/> by <paramref name="member"/>, or clears the sort when it is null.</summary>
        public void ApplySort(string member, bool descending)
        {
            if (_rowsView == null) return;
            using (_rowsView.DeferRefresh())
            {
                _rowsView.SortDescriptions.Clear();
                if (!string.IsNullOrEmpty(member))
                    _rowsView.SortDescriptions.Add(new SortDescription(member,
                        descending ? ListSortDirection.Descending : ListSortDirection.Ascending));
            }
            SortColumn = string.IsNullOrEmpty(member) ? null : member;
            SortDescending = descending;
            OnPropertyChanged(nameof(SortText));
        }

        /// <summary>"sorted by Status" or an empty string, for the line above the grid.</summary>
        public string SortText => SortColumn == null
            ? string.Empty
            : $"sorted by {SortLabel(SortColumn)} {(SortDescending ? "↓" : "↑")}";

        private static string SortLabel(string member) => member switch
        {
            nameof(PreviewRowViewModel.ViewName) => "View",
            nameof(PreviewRowViewModel.PlainOldText) => "Current text",
            nameof(PreviewRowViewModel.PlainNewText) => "New text",
            nameof(PreviewRowViewModel.StatusRank) => "Status",
            nameof(PreviewRowViewModel.MatchCount) => "Matches",
            nameof(PreviewRowViewModel.CharCount) => "Size",
            nameof(PreviewRowViewModel.NoteId) => "Note id",
            _ => member
        };

        // ── Rows picked in the grid ─────────────────────────────────────────

        /// <summary>
        /// The rows selected in the grid (Ctrl-click, Shift-click), set by the window's code-behind.
        /// The bulk tick commands work on these.
        /// </summary>
        public IList SelectedGridRows { get; set; } = new List<PreviewRowViewModel>();

        /// <summary>Rows the filter and the chip leave visible, in the order the grid shows them.</summary>
        public IReadOnlyList<PreviewRowViewModel> VisibleRows
            => _rowsView?.Cast<PreviewRowViewModel>().ToList() ?? (IReadOnlyList<PreviewRowViewModel>)Array.Empty<PreviewRowViewModel>();

        private List<PreviewRowViewModel> Selected()
            => SelectedGridRows?.OfType<PreviewRowViewModel>().ToList() ?? new List<PreviewRowViewModel>();

        /// <summary>True when the grid has a selection and the window is not showing an Apply result.</summary>
        public bool HasEditableSelection => !IsAfterPhase && Selected().Any(r => r.IsEditable);

        /// <summary>Called by the window whenever the grid's selection changed.</summary>
        public void NotifySelectionChanged()
        {
            OnPropertyChanged(nameof(HasEditableSelection));
            OnPropertyChanged(nameof(SelectionText));
            TickSelectedCommand.NotifyCanExecuteChanged();
            UntickSelectedCommand.NotifyCanExecuteChanged();
            TickOnlySelectedCommand.NotifyCanExecuteChanged();
            CopySelectedRowsCommand.NotifyCanExecuteChanged();
        }

        /// <summary>"3 rows picked", or an empty string when nothing is picked.</summary>
        public string SelectionText
        {
            get
            {
                int n = Selected().Count;
                return n <= 1 ? string.Empty : $"{n} rows picked";
            }
        }

        // ── Bulk ticks ──────────────────────────────────────────────────────

        /// <summary>Ticks every selected row that can change.</summary>
        [RelayCommand(CanExecute = nameof(HasEditableSelection))]
        private void TickSelected() => SetIncluded(Selected(), true, "Ticked");

        /// <summary>Unticks every selected row.</summary>
        [RelayCommand(CanExecute = nameof(HasEditableSelection))]
        private void UntickSelected() => SetIncluded(Selected(), false, "Unticked");

        /// <summary>Ticks the selected rows and unticks every other row.</summary>
        [RelayCommand(CanExecute = nameof(HasEditableSelection))]
        private void TickOnlySelected()
        {
            if (IsAfterPhase) return;
            var keep = new HashSet<long>(Selected().Where(r => r.IsEditable).Select(r => r.NoteId));
            if (keep.Count == 0) return;
            _bulkRows = true;
            try
            {
                foreach (var row in Rows.Where(r => r.IsEditable))
                    row.IsIncluded = keep.Contains(row.NoteId);
            }
            finally
            {
                _bulkRows = false;
            }
            UpdateCounts();
            AddLog(LogLevel.Info, $"Ticked {keep.Count} picked row(s) only; every other row is unticked.");
        }

        /// <summary>Swaps ticked and unticked on every shown row that can change.</summary>
        [RelayCommand(CanExecute = nameof(CanEditShownRows))]
        private void InvertShownTicks()
        {
            var rows = VisibleRows.Where(r => r.IsEditable).ToList();
            if (rows.Count == 0) return;
            _bulkRows = true;
            try
            {
                foreach (var row in rows) row.IsIncluded = !row.IsIncluded;
            }
            finally
            {
                _bulkRows = false;
            }
            UpdateCounts();
            AddLog(LogLevel.Info, $"Ticks swapped on {rows.Count} shown row(s).");
        }

        private bool CanEditShownRows() => !IsAfterPhase && VisibleRows.Any(r => r.IsEditable);

        /// <summary>Ticks or unticks <paramref name="rows"/> as one change, then updates the summary once.</summary>
        private void SetIncluded(IEnumerable<PreviewRowViewModel> rows, bool value, string verb = null)
        {
            var list = rows.Where(r => r.IsEditable).ToList();
            if (list.Count == 0) return;
            _bulkRows = true;
            try
            {
                foreach (var row in list) row.IsIncluded = value;
            }
            finally
            {
                _bulkRows = false;
            }
            UpdateCounts();
            if (verb != null) AddLog(LogLevel.Info, $"{verb} {list.Count} row(s).");
        }

        // ── Export ──────────────────────────────────────────────────────────

        /// <summary>Column headings of the copied and exported table.</summary>
        private static readonly string[] ExportHeaders =
            { "Ticked", "View", "View type", "Matches", "Lines", "Characters", "Current text", "New text", "Status", "Note id" };

        private static IEnumerable<string> ExportCells(PreviewRowViewModel r) => new[]
        {
            r.IsIncluded ? "yes" : "no",
            r.ViewName,
            r.ViewType,
            r.MatchCount.ToString(CultureInfo.InvariantCulture),
            r.LineCount.ToString(CultureInfo.InvariantCulture),
            r.CharCount.ToString(CultureInfo.InvariantCulture),
            r.PlainOldText,
            r.PlainNewText,
            r.StatusText,
            r.NoteIdText
        };

        /// <summary>Copies every shown row to the clipboard as tab-separated text (pastes into Excel).</summary>
        [RelayCommand(CanExecute = nameof(HasRows))]
        private void CopyTable()
        {
            var rows = VisibleRows;
            if (rows.Count == 0)
            {
                AddLog(LogLevel.Warning, "Nothing to copy: no row is shown.");
                return;
            }
            var text = new StringBuilder();
            text.AppendLine(string.Join("\t", ExportHeaders));
            foreach (var row in rows)
                text.AppendLine(string.Join("\t", ExportCells(row).Select(c => c.Replace('\t', ' '))));
            CopyToClipboard(text.ToString(), $"Copied the preview table: {rows.Count} row(s), {ExportHeaders.Length} columns.");
        }

        /// <summary>Copies the selected rows to the clipboard as tab-separated text.</summary>
        [RelayCommand(CanExecute = nameof(HasGridSelection))]
        private void CopySelectedRows()
        {
            var rows = Selected();
            if (rows.Count == 0) return;
            var text = new StringBuilder();
            text.AppendLine(string.Join("\t", ExportHeaders));
            foreach (var row in rows)
                text.AppendLine(string.Join("\t", ExportCells(row).Select(c => c.Replace('\t', ' '))));
            CopyToClipboard(text.ToString(), $"Copied {rows.Count} picked row(s) as a table.");
        }

        private bool HasGridSelection() => Selected().Count > 0;

        /// <summary>Writes every shown row to a CSV file the user picks.</summary>
        [RelayCommand(CanExecute = nameof(HasRows))]
        private void ExportCsv()
        {
            var rows = VisibleRows;
            if (rows.Count == 0)
            {
                AddLog(LogLevel.Warning, "Nothing to export: no row is shown.");
                return;
            }

            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                FileName = CsvFileName(),
                DefaultExt = ".csv",
                Filter = "CSV file (*.csv)|*.csv",
                AddExtension = true,
                OverwritePrompt = true
            };
            if (dialog.ShowDialog() != true) return;

            try
            {
                var text = new StringBuilder();
                text.AppendLine(string.Join(",", ExportHeaders.Select(Csv)));
                foreach (var row in rows)
                    text.AppendLine(string.Join(",", ExportCells(row).Select(Csv)));
                // UTF-8 with a BOM: Excel then reads the ↵ and · characters correctly.
                File.WriteAllText(dialog.FileName, text.ToString(), new UTF8Encoding(true));
                AddLog(LogLevel.Success, $"Exported {rows.Count} row(s) → {dialog.FileName}");
            }
            catch (Exception ex)
            {
                // A locked file, a removed drive or a folder the user cannot write to: the preview is unaffected.
                AddLog(LogLevel.Error, $"Could not write the CSV file ({ex.Message}). Pick another folder, or use Copy table.");
            }
        }

        private string CsvFileName()
        {
            string scope = CurrentScope?.ShortLabel ?? "preview";
            foreach (char bad in Path.GetInvalidFileNameChars())
                scope = scope.Replace(bad, '_');
            return $"SheetTextReplace_{scope}_{DateTime.Now:yyyyMMdd_HHmm}.csv";
        }

        private static string Csv(string value)
        {
            value ??= string.Empty;
            return value.IndexOfAny(new[] { ',', '"', '\n', '\r' }) < 0
                ? value
                : "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        // ── Reset ───────────────────────────────────────────────────────────

        /// <summary>Puts the grid back to its plain look: no filter, no grouping, no optional columns, read order.</summary>
        [RelayCommand]
        private void ResetGridView()
        {
            _gridSuspend = true;
            try
            {
                RowFilterText = string.Empty;
                StatusFilter = StatusFilters.First(o => o.Key == FilterAll);
                GroupByView = false;
                ShowMatchesColumn = false;
                ShowSizeColumn = false;
                ShowIdColumn = false;
                CompactRows = false;
            }
            finally
            {
                _gridSuspend = false;
            }
            ApplyGrouping();
            ApplySort(null, false);
            RefreshGridView();
            SaveSettings();
            AddLog(LogLevel.Info, "Preview grid reset: no filter, no grouping, no extra columns, rows in the order they were read.");
        }

        // ── Housekeeping ────────────────────────────────────────────────────

        /// <summary>
        /// Re-runs the filter and refreshes the chip counts and the "x of y shown" line. Called after
        /// the rows were rebuilt and after anything that changes which rows are shown.
        /// </summary>
        private void RefreshGridView()
        {
            if (_gridSuspend || _rowsView == null) return;
            _rowsView.Refresh();
            UpdateGridCounts();
        }

        private void UpdateGridCounts()
        {
            if (_rowsView == null) return;

            foreach (var option in StatusFilters)
            {
                option.Count = Rows.Count(option.Matches);
                option.IsVisible = IsAfterPhase ? option.ForAfter : option.ForBefore;
            }

            // The chips change with the phase: fall back to All when the one in use is no longer shown.
            if (StatusFilter != null && !StatusFilter.IsVisible)
            {
                _gridSuspend = true;
                try { StatusFilter = StatusFilters.First(o => o.Key == FilterAll); }
                finally { _gridSuspend = false; }
                _rowsView.Refresh();
            }

            int shown = _rowsView.Count;
            ShownRowsText = Rows.Count == 0
                ? string.Empty
                : shown == Rows.Count
                    ? $"{Rows.Count} row{(Rows.Count == 1 ? "" : "s")}"
                    : $"{shown} of {Rows.Count} rows shown";
            OnPropertyChanged(nameof(HasRowFilter));
            OnPropertyChanged(nameof(ColumnsButtonText));
            NotifySelectionChanged();
            InvertShownTicksCommand.NotifyCanExecuteChanged();
            CopyTableCommand.NotifyCanExecuteChanged();
            ExportCsvCommand.NotifyCanExecuteChanged();
        }

        /// <summary>"12 of 40 rows shown", above the grid.</summary>
        [ObservableProperty] private string shownRowsText = string.Empty;

        /// <summary>
        /// Apply swaps the status chips (Changed / Skipped / Failed instead of Will change / Excluded /
        /// Cannot change), so the chip counts and the selection commands are read again.
        /// </summary>
        partial void OnIsAfterPhaseChanged(bool value) => RefreshGridView();

        /// <summary>Applies the grid set-up read from settings.json (null for a version-1 file).</summary>
        private void ApplyGridSettings(GridSettings grid)
        {
            if (grid == null) return;
            _gridSuspend = true;
            try
            {
                GroupByView = grid.GroupByView;
                ShowMatchesColumn = grid.ShowMatchesColumn;
                ShowSizeColumn = grid.ShowSizeColumn;
                ShowIdColumn = grid.ShowIdColumn;
                CompactRows = grid.CompactRows;
                var chip = StatusFilters.FirstOrDefault(o => o.Key == grid.StatusFilter && o.ForBefore);
                StatusFilter = chip ?? StatusFilters.First(o => o.Key == FilterAll);
            }
            finally
            {
                _gridSuspend = false;
            }
            ApplyGrouping();
            ApplySort(grid.SortColumn, grid.SortDescending);
            RefreshGridView();
        }

        /// <summary>The grid set-up to write to settings.json.</summary>
        private GridSettings CurrentGridSettings() => new()
        {
            GroupByView = GroupByView,
            ShowMatchesColumn = ShowMatchesColumn,
            ShowSizeColumn = ShowSizeColumn,
            ShowIdColumn = ShowIdColumn,
            CompactRows = CompactRows,
            StatusFilter = StatusFilter?.Key ?? FilterAll,
            SortColumn = SortColumn,
            SortDescending = SortDescending
        };
    }

    /// <summary>
    /// One status chip above the preview grid: its label, how many rows it matches and whether it is
    /// shown before Apply, after Apply, or both.
    /// </summary>
    public partial class RowFilterOption : ObservableObject
    {
        private readonly Func<PreviewRowViewModel, bool> _matches;

        /// <summary>Creates a chip. <paramref name="both"/> shows it in both phases.</summary>
        public RowFilterOption(string key, string label, string tip, Func<PreviewRowViewModel, bool> matches,
            bool before = false, bool after = false, bool both = false)
        {
            Key = key;
            Label = label;
            Tip = tip;
            _matches = matches;
            ForBefore = before || both;
            ForAfter = after || both;
        }

        /// <summary>Key written to settings.json.</summary>
        public string Key { get; }

        /// <summary>Chip label.</summary>
        public string Label { get; }

        /// <summary>Chip tooltip.</summary>
        public string Tip { get; }

        /// <summary>The chip is shown before Apply.</summary>
        public bool ForBefore { get; }

        /// <summary>The chip is shown after Apply.</summary>
        public bool ForAfter { get; }

        /// <summary>"Excluded 4".</summary>
        public string Text => $"{Label}  {Count}";

        /// <summary>Rows this chip matches.</summary>
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(Text))]
        private int count;

        /// <summary>The chip is shown in the current phase.</summary>
        [ObservableProperty] private bool isVisible = true;

        /// <summary>True when <paramref name="row"/> passes this chip.</summary>
        public bool Matches(PreviewRowViewModel row) => row != null && _matches(row);

        /// <inheritdoc/>
        public override string ToString() => Text;
    }
}
