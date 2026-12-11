using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Revit26_Plugin_Revised.SectionRoofDetailLines.V004.Core.Grid;
using Revit26_Plugin_Revised.SectionRoofDetailLines.V004.Core.Models;
using Revit26_Plugin_Revised.Shared.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Data;

namespace Revit26_Plugin_Revised.SectionRoofDetailLines.V004.UI.ViewModels
{
    /// <summary>How a column's filter pop-up collects what to keep.</summary>
    public enum ColumnFilterKind
    {
        /// <summary>A tick list of the column's distinct values.</summary>
        Ticks,

        /// <summary>A "contains" text box.</summary>
        Contains,

        /// <summary>A smallest and largest value.</summary>
        Range
    }

    /// <summary>One value in a tick-list filter pop-up.</summary>
    public sealed partial class FilterItemViewModel : ObservableObject
    {
        /// <summary>The value as the column shows it.</summary>
        public string Value { get; init; }

        /// <summary>Whether rows with this value are kept.</summary>
        [ObservableProperty]
        private bool _isTicked = true;
    }

    /// <summary>The filter pop-up of one column of the sections grid.</summary>
    public sealed partial class ColumnFilterViewModel : ObservableObject
    {
        /// <summary>Column name as <see cref="GridColumns"/> spells it.</summary>
        public string Column { get; init; }

        /// <summary>What the pop-up's title bar reads.</summary>
        public string Title => "Filter: " + Heading;

        /// <summary>The column's heading, in the words the grid shows.</summary>
        public string Heading { get; init; }

        /// <summary>Tick list, contains, or range.</summary>
        public ColumnFilterKind Kind { get; init; }

        /// <summary>The values to tick, for <see cref="ColumnFilterKind.Ticks"/>.</summary>
        public ObservableCollection<FilterItemViewModel> Items { get; } = new();

        /// <summary>True for a tick list.</summary>
        public bool IsTicks => Kind == ColumnFilterKind.Ticks;

        /// <summary>True for a contains box.</summary>
        public bool IsContains => Kind == ColumnFilterKind.Contains;

        /// <summary>True for a smallest–largest range.</summary>
        public bool IsRange => Kind == ColumnFilterKind.Range;

        /// <summary>Text the column must contain.</summary>
        [ObservableProperty]
        private string _containsText = string.Empty;

        /// <summary>Smallest value to keep.</summary>
        [ObservableProperty]
        private string _minText = string.Empty;

        /// <summary>Largest value to keep.</summary>
        [ObservableProperty]
        private string _maxText = string.Empty;
    }

    // The sections grid half of the view model: the rows, the ticks, the column filters, the sort
    // and the grouping. The XML summary of the type is on the main partial, in
    // ViewModel_SectionRoofDetailLines.cs, so it is not repeated here.
    public partial class ViewModel_SectionRoofDetailLines
    {
        // Every section the current source offered, whether the grid is showing it or not. The
        // grid's rows are rebuilt from this list, so a row hidden by a filter still exists and
        // still keeps its tick.
        private readonly List<SectionRow> _allRows = new();

        // Ticks live here, keyed by view id, not on the row view models: the rows are rebuilt
        // whenever a filter, the sort or the grouping changes, and a tick must survive that.
        private readonly HashSet<long> _ticked = new();

        // The target behind each row, so a phase-2 element read and a run's result can be written
        // back onto the snapshot the rest of the window reads.
        private readonly Dictionary<long, SectionTarget> _targets = new();

        private bool _rebuilding;

        /// <summary>Raised after the sort changed, so the window can redraw its header arrows.</summary>
        public event EventHandler SortChanged;

        /// <summary>Raised after the grid's rows were rebuilt, so the window can restore its columns.</summary>
        public event EventHandler RowsRebuilt;

        /// <summary>The rows the grid is showing: filtered and sorted, newest state each rebuild.</summary>
        public ObservableCollection<SectionRowViewModel> Sections { get; } = new();

        /// <summary>
        /// The grid's items source. Only the grouping goes through this view — the filtering and
        /// the sorting are done in <see cref="GridQuery"/> and <see cref="Sections"/> is rebuilt, so
        /// what the grid shows and what a run covers can never drift apart.
        /// </summary>
        public ListCollectionView SectionsView { get; }

        /// <summary>Filters, sort, grouping and column layout, saved with the tool's settings.</summary>
        public GridState State { get; private set; } = new();

        /// <summary>The open column filter pop-up; null when none is open.</summary>
        [ObservableProperty]
        private ColumnFilterViewModel _activeFilter;

        /// <summary>One line under the grid: how many sections are listed, and what is held back.</summary>
        [ObservableProperty]
        private string _listingNote = string.Empty;

        /// <summary>True when a filter is on and it has left the grid empty.</summary>
        [ObservableProperty]
        private bool _noSectionMatches;

        /// <summary>Columns that have a filter on, so the window can mark their headers.</summary>
        public IReadOnlyCollection<string> FilteredColumns => new HashSet<string>(
            (State.TickFilters ?? new Dictionary<string, HashSet<string>>())
                .Where(f => f.Value != null && f.Value.Count > 0).Select(f => f.Key)
            .Concat((State.Contains ?? new Dictionary<string, string>())
                .Where(f => !string.IsNullOrWhiteSpace(f.Value)).Select(f => f.Key))
            .Concat(State.ScaleMin.HasValue || State.ScaleMax.HasValue
                ? new[] { GridColumns.Scale }
                : Array.Empty<string>()));

        // ── Listing: sections already on a sheet ──────────────────────────────

        /// <summary>
        /// Whether sections already placed on a sheet are listed. A placed section appears in the
        /// grid if and only if this is true; with it off the grid lists only the sections that are
        /// on no sheet — the ones a sheet-driven run could never reach.
        /// <para>
        /// It changes what is <em>listed</em>, not just what is shown, so it runs ahead of every
        /// column filter. A placed section it hides keeps its tick and is still drawn, the same way
        /// a row hidden by the search is.
        /// </para>
        /// </summary>
        public bool IncludePlacedSections
        {
            get => State.IncludePlacedSections;
            set
            {
                if (State.IncludePlacedSections == value) return;
                State.IncludePlacedSections = value;
                OnPropertyChanged();
                RebuildRows();
                AddLog(LogLevel.Info, value
                    ? "Sections already on a sheet are listed."
                    : "Only sections that are on no sheet are listed.");
            }
        }

        /// <summary>
        /// False while the source is the active sheet, where every section is on that sheet by
        /// definition and hiding the placed ones would empty the grid. The window disables the tick
        /// box then and says why.
        /// </summary>
        public bool CanChoosePlacedSections => SectionSource != SectionSourceKind.ActiveSheet;

        /// <summary>Why the placed-sections tick box is disabled, for its tooltip.</summary>
        public string PlacedSectionsHint => CanChoosePlacedSections
            ? "Untick to list only the sections that are on no sheet."
            : "Every section of the active sheet is on that sheet, so there is nothing to hide here. "
              + "Switch the source to \"All sections in model\" to use this.";

        // ── Grouping ──────────────────────────────────────────────────────────

        /// <summary>The columns the grid can group by.</summary>
        public IReadOnlyList<string> GroupByOptions => GridColumns.Groupable;

        /// <summary>Which column the grid groups by; <see cref="GridColumns.GroupNone"/> for none.</summary>
        public string GroupBy
        {
            get => State.GroupBy;
            set
            {
                if (string.Equals(State.GroupBy, value, StringComparison.Ordinal)) return;
                State.GroupBy = string.IsNullOrWhiteSpace(value) ? GridColumns.GroupNone : value;
                OnPropertyChanged();
                RebuildRows();
            }
        }

        // ── Search ────────────────────────────────────────────────────────────

        /// <summary>Text looked for across every column of the grid.</summary>
        public string SectionSearchText
        {
            get => State.Search;
            set
            {
                if (string.Equals(State.Search, value, StringComparison.Ordinal)) return;
                State.Search = value ?? string.Empty;
                OnPropertyChanged();
                RebuildRows();
            }
        }

        // ── Ticks ─────────────────────────────────────────────────────────────

        /// <summary>
        /// The header check box: true when every row the grid shows that can be drawn in is ticked,
        /// false when none is, null when it is a mix. Setting it ticks or unticks the rows the grid
        /// is showing.
        /// </summary>
        public bool? AllTicked
        {
            get => GridTicks.HeaderState(Sections.Select(r => r.Row), _ticked);
            set => SetVisibleTicks(value == true ? TickAction.Tick : TickAction.Untick);
        }

        /// <summary>Ticks every row the grid is showing that can be drawn in.</summary>
        [RelayCommand]
        private void TickVisible() => SetVisibleTicks(TickAction.Tick);

        /// <summary>Unticks every row the grid is showing; a hidden row keeps its tick.</summary>
        [RelayCommand]
        private void UntickVisible() => SetVisibleTicks(TickAction.Untick);

        /// <summary>Ticks what is unticked and unticks what is ticked, among the rows shown.</summary>
        [RelayCommand]
        private void InvertVisible() => SetVisibleTicks(TickAction.Invert);

        /// <summary>
        /// Applies <paramref name="action"/> to the rows the grid is showing, in one pass: the ticks
        /// are worked out by <see cref="GridTicks"/>, written to the rows without each one reporting
        /// back, and the counts are settled once at the end.
        /// </summary>
        private void SetVisibleTicks(TickAction action)
        {
            HashSet<long> next = GridTicks.Apply(Sections.Select(r => r.Row), _ticked, action);

            _ticked.Clear();
            foreach (long key in next) _ticked.Add(key);

            Batched(() =>
            {
                foreach (SectionRowViewModel row in Sections)
                    row.SetTickSilently(_ticked.Contains(row.ViewKey));
            });

            OnPropertyChanged(nameof(AllTicked));
            OnTicksChanged();
        }

        /// <summary>A single row's tick changed: keep the set and the header box in step.</summary>
        private void OnRowTickChanged(SectionRowViewModel row)
        {
            if (row == null) return;

            if (row.IsTicked) _ticked.Add(row.ViewKey);
            else _ticked.Remove(row.ViewKey);

            if (_rebuilding) return;

            OnPropertyChanged(nameof(AllTicked));
            RefreshCards();
            OnTicksChanged();
        }

        /// <summary>The ticked sections, in the order the grid lists them.</summary>
        private List<SectionRow> TickedRows()
            => _allRows.Where(r => _ticked.Contains(r.ViewKey) && r.CanDraw).ToList();

        // ── Column filters ────────────────────────────────────────────────────

        /// <summary>
        /// Opens the filter pop-up for <paramref name="column"/>, filled in from the filter already
        /// on it. The tick list offers the values the rows actually carry, so it can never offer one
        /// that would show nothing.
        /// </summary>
        public void OpenFilter(string column)
        {
            if (string.IsNullOrWhiteSpace(column)) return;

            ColumnFilterKind kind = FilterKind(column);
            var filter = new ColumnFilterViewModel
            {
                Column = column,
                Heading = Heading(column),
                Kind = kind
            };

            switch (kind)
            {
                case ColumnFilterKind.Contains:
                    filter.ContainsText = State.Contains.TryGetValue(column, out string text) ? text : string.Empty;
                    break;

                case ColumnFilterKind.Range:
                    filter.MinText = State.ScaleMin?.ToString() ?? string.Empty;
                    filter.MaxText = State.ScaleMax?.ToString() ?? string.Empty;
                    break;

                default:
                    State.TickFilters.TryGetValue(column, out HashSet<string> kept);
                    foreach (string value in GridQuery.DistinctValues(_allRows, State, column))
                    {
                        filter.Items.Add(new FilterItemViewModel
                        {
                            Value = value,
                            // No filter on the column means everything is kept, so every box starts ticked.
                            IsTicked = kept == null || kept.Count == 0 || kept.Contains(value)
                        });
                    }
                    break;
            }

            ActiveFilter = filter;
        }

        /// <summary>Puts the open pop-up's filter on its column and closes the pop-up.</summary>
        [RelayCommand]
        private void ApplyFilter()
        {
            ColumnFilterViewModel filter = ActiveFilter;
            if (filter == null) return;

            switch (filter.Kind)
            {
                case ColumnFilterKind.Contains:
                    if (string.IsNullOrWhiteSpace(filter.ContainsText)) State.Contains.Remove(filter.Column);
                    else State.Contains[filter.Column] = filter.ContainsText.Trim();
                    break;

                case ColumnFilterKind.Range:
                    State.ScaleMin = ParseRange(filter.MinText);
                    State.ScaleMax = ParseRange(filter.MaxText);
                    break;

                default:
                    var kept = new HashSet<string>(
                        filter.Items.Where(i => i.IsTicked).Select(i => i.Value),
                        StringComparer.OrdinalIgnoreCase);

                    // Everything ticked is the same as no filter, and is stored as none so the
                    // header shows no marker and the filter count stays honest.
                    if (kept.Count == filter.Items.Count) State.TickFilters.Remove(filter.Column);
                    else State.TickFilters[filter.Column] = kept;
                    break;
            }

            ActiveFilter = null;
            State.Normalize();
            RebuildRows();
        }

        /// <summary>Takes the filter off the open pop-up's column and closes the pop-up.</summary>
        [RelayCommand]
        private void ClearFilter()
        {
            ColumnFilterViewModel filter = ActiveFilter;
            if (filter == null) return;

            State.Contains.Remove(filter.Column);
            State.TickFilters.Remove(filter.Column);
            if (filter.Kind == ColumnFilterKind.Range) State.ScaleMin = State.ScaleMax = null;

            ActiveFilter = null;
            RebuildRows();
        }

        /// <summary>Closes the open pop-up, leaving the column's filter as it was.</summary>
        [RelayCommand]
        private void CancelFilter() => ActiveFilter = null;

        /// <summary>Ticks ("all") or unticks ("none") every value in the open tick-list pop-up.</summary>
        /// <param name="check">"all" to tick everything, anything else to untick everything.</param>
        [RelayCommand]
        private void FilterSelectAll(string check)
        {
            if (ActiveFilter == null) return;
            bool on = string.Equals(check, "all", StringComparison.OrdinalIgnoreCase);
            foreach (FilterItemViewModel item in ActiveFilter.Items) item.IsTicked = on;
        }

        /// <summary>
        /// Takes every column filter and the search off, and lists the placed sections again — the
        /// one button that puts the grid back to showing everything the source offered.
        /// </summary>
        [RelayCommand]
        private void ClearFilters()
        {
            State.Clear();
            State.IncludePlacedSections = true;
            OnPropertyChanged(nameof(IncludePlacedSections));
            OnPropertyChanged(nameof(SectionSearchText));
            RebuildRows();
        }

        // ── Sorting ───────────────────────────────────────────────────────────

        /// <summary>
        /// Sorts by <paramref name="column"/>. A plain click sorts by it alone, and clicking the
        /// column already sorted turns it round; with <paramref name="additive"/> (Shift+click) the
        /// column is added under the sort already in force, so several columns can be stacked.
        /// </summary>
        public void SortBy(string column, bool additive)
        {
            if (string.IsNullOrWhiteSpace(column)) return;

            State.Sort ??= new List<SortKey>();
            SortKey existing = State.Sort.FirstOrDefault(
                k => string.Equals(k.Column, column, StringComparison.Ordinal));

            if (!additive)
            {
                bool descending = existing != null && !existing.Descending;
                State.Sort.Clear();
                State.Sort.Add(new SortKey(column, descending));
            }
            else if (existing != null)
            {
                existing.Descending = !existing.Descending;
            }
            else
            {
                State.Sort.Add(new SortKey(column, false));
            }

            RebuildRows();
            SortChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// How <paramref name="column"/> is sorted: 1 ascending, -1 descending, 0 not sorted — what
        /// the window's header arrows read.
        /// </summary>
        public int SortDirection(string column)
        {
            SortKey key = (State.Sort ?? new List<SortKey>())
                .FirstOrDefault(k => string.Equals(k.Column, column, StringComparison.Ordinal));
            if (key == null) return 0;
            return key.Descending ? -1 : 1;
        }

        // ── Rebuilding ────────────────────────────────────────────────────────

        /// <summary>
        /// Rebuilds the grid from <see cref="_allRows"/> and <see cref="State"/>.
        /// <para>
        /// The group descriptions are changed inside a <c>DeferRefresh</c> and <em>before</em> the
        /// rows go back in: WPF groups each item as it is added, so a grouping set afterwards would
        /// leave the view holding rows it has not grouped.
        /// </para>
        /// </summary>
        private void RebuildRows()
        {
            IReadOnlyList<SectionRow> shown = GridQuery.Apply(_allRows, State);
            ListingCount counted = GridQuery.Count(_allRows, State);

            _rebuilding = true;
            try
            {
                Sections.Clear();

                using (SectionsView.DeferRefresh())
                {
                    SectionsView.GroupDescriptions.Clear();
                    if (!string.IsNullOrWhiteSpace(State.GroupBy) && State.GroupBy != GridColumns.GroupNone)
                        SectionsView.GroupDescriptions.Add(
                            new PropertyGroupDescription(nameof(SectionRowViewModel.GroupKey)));
                }

                foreach (SectionRow row in shown)
                {
                    Sections.Add(new SectionRowViewModel(row, _ticked.Contains(row.ViewKey), OnRowTickChanged)
                    {
                        GroupKey = GridQuery.GroupKey(row, State.GroupBy) ?? string.Empty
                    });
                }
            }
            finally
            {
                _rebuilding = false;
            }

            ListingNote = CountLine(counted);
            NoSectionMatches = counted.Listed == 0 && _allRows.Count > 0;

            OnPropertyChanged(nameof(AllTicked));
            OnPropertyChanged(nameof(FilteredColumns));
            RefreshCards();
            RowsRebuilt?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// The line under the grid. It always says what is being held back, so narrowing the list
        /// never makes a section disappear without a word.
        /// </summary>
        private string CountLine(ListingCount counted)
        {
            if (_allRows.Count == 0) return "No section to list.";

            var parts = new List<string> { $"{counted.Listed} section(s) listed" };
            if (counted.PlacedHidden > 0) parts.Add($"{counted.PlacedHidden} on a sheet hidden");
            if (counted.FilteredOut > 0) parts.Add($"{counted.FilteredOut} filtered out");

            int ticked = _ticked.Count;
            parts.Add(ticked == 1 ? "1 ticked for the run" : $"{ticked} ticked for the run");

            return string.Join(" · ", parts);
        }

        /// <summary>
        /// Replaces the grid's rows from <paramref name="targets"/>, keeping the ticks of the
        /// sections that are still there and dropping the rest.
        /// </summary>
        private void LoadRows(IEnumerable<SectionTarget> targets, bool resetTicks)
        {
            _allRows.Clear();
            _targets.Clear();

            foreach (SectionTarget target in targets ?? Enumerable.Empty<SectionTarget>())
            {
                _allRows.Add(target.ToRow());
                _targets[target.ViewKey] = target;
            }

            if (resetTicks)
            {
                // V004: tick every section when the source is a sheet; otherwise cap at MaxSectionsPerRun.
                IReadOnlyList<SectionRow> shown = GridQuery.Apply(_allRows, State);
                int cap = _snapshot.SectionSource == SectionSourceKind.ActiveSheet ? int.MaxValue : MaxSectionsPerRun;
                HashSet<long> initial = GridTicks.Initial(shown, cap);
                _ticked.Clear();
                foreach (long key in initial) _ticked.Add(key);
            }
            else
            {
                _ticked.RemoveWhere(key => !_targets.ContainsKey(key));
            }

            RebuildRows();
        }

        /// <summary>
        /// Writes what the reader or a run found back onto the rows, in place, and refreshes the
        /// ones the grid is showing without rebuilding it — so a read does not move the user's
        /// scroll position or lose the row they were looking at.
        /// </summary>
        private void RefreshRowsFromTargets()
        {
            foreach (SectionRow row in _allRows)
            {
                if (!_targets.TryGetValue(row.ViewKey, out SectionTarget target)) continue;
                row.RoofCount = target.RoofCount;
                row.WallCount = target.WallCount;
                row.ElementCount = target.ElementCount;
                row.LockReason = target.LockReason;
            }

            foreach (SectionRowViewModel shown in Sections) shown.Refresh();

            // A row the read has just found to be locked cannot stay in the run.
            _ticked.RemoveWhere(key => _allRows.Any(r => r.ViewKey == key && !r.CanDraw));

            ListingNote = CountLine(GridQuery.Count(_allRows, State));
            OnPropertyChanged(nameof(AllTicked));
        }

        /// <summary>Which kind of pop-up a column's filter uses.</summary>
        private static ColumnFilterKind FilterKind(string column) => column switch
        {
            GridColumns.Sheet => ColumnFilterKind.Contains,
            GridColumns.Detail => ColumnFilterKind.Contains,
            GridColumns.Section => ColumnFilterKind.Contains,
            GridColumns.Result => ColumnFilterKind.Contains,
            GridColumns.Scale => ColumnFilterKind.Range,
            _ => ColumnFilterKind.Ticks
        };

        /// <summary>A column's heading, in the words the grid shows.</summary>
        private static string Heading(string column) => column switch
        {
            GridColumns.Detail => "Detail no.",
            GridColumns.OnSheet => "On sheet",
            GridColumns.Elements => "Elements cut",
            _ => column
        };

        private static int? ParseRange(string text)
        {
            int value = GridQuery.ParseScale(text);
            return value > 0 ? value : null;
        }
    }
}
