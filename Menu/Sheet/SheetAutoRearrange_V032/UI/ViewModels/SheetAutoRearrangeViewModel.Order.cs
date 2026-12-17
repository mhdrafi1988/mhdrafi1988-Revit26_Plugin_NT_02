using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using Autodesk.Revit.DB;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Revit26_Plugin_Revised.Shared.Models;
using Revit26_Plugin_Revised.SheetAutoRearrange.V032.Core.Models;
using Revit26_Plugin_Revised.SheetAutoRearrange.V032.Core.Services;

namespace Revit26_Plugin_Revised.SheetAutoRearrange.V032.UI.ViewModels
{
    /// <summary>One entry of a placement-rule dropdown: the value and its label.</summary>
    public sealed record GroupRuleOption(GroupPlacementRule Value, string Name, string Description);

    /// <summary>
    /// V031 NEW: the Order tab. The user sets the order of view-type groups and of the views inside them
    /// (drag and drop, or the arrow buttons), a placement rule per group, whether the order is kept exactly or
    /// only breaks ties, and saves the lot as named presets.
    ///
    /// The view order is one list of viewport ids (<see cref="_viewOrder"/>) shared by the grouped and the
    /// ungrouped display, so switching "Group by view type" never loses it. It starts in the sheet's reading
    /// order (top row first, left to right) and survives a Refresh; new views go at the end.
    /// </summary>
    public partial class SheetAutoRearrangeViewModel
    {
        /// <summary>Master view order (viewport id values).</summary>
        private readonly List<long> _viewOrder = new();

        /// <summary>Saved placement rule per view type, including types not on this sheet (kept for the next sheet).</summary>
        private readonly Dictionary<ViewType, GroupPlacementRule> _savedRules = new();

        /// <summary>The single row shown when grouping is off.</summary>
        private readonly PriorityGroupRow _allViewsRow = new(ViewType.Undefined, "All views", isAllViews: true);

        /// <summary>How the view order is used (Best fit / Keep my order).</summary>
        [ObservableProperty] private ViewOrderMode viewOrderMode = ViewOrderMode.BestFit;

        /// <summary>Rows the Order tab shows: the non-empty view-type groups in rank order, or the "All views" row.</summary>
        [ObservableProperty] private ObservableCollection<PriorityGroupRow> orderGroups = new();

        /// <summary>Bumped whenever the order or a rule changes, so the window redraws the preview.</summary>
        [ObservableProperty] private int orderVersion;

        /// <summary>Saved presets.</summary>
        [ObservableProperty] private ObservableCollection<OrderPreset> presets = new();

        /// <summary>Preset picked in the dropdown.</summary>
        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(ApplyPresetCommand))]
        [NotifyCanExecuteChangedFor(nameof(DeletePresetCommand))]
        private OrderPreset? selectedPreset;

        /// <summary>Name typed for Save preset.</summary>
        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(SavePresetCommand))]
        private string newPresetName = string.Empty;

        /// <summary>Choices for every group's placement dropdown.</summary>
        public IReadOnlyList<GroupRuleOption> RuleOptions { get; } = new[]
        {
            new GroupRuleOption(GroupPlacementRule.NewRow, "New row", "Starts below the groups before it."),
            new GroupRuleOption(GroupPlacementRule.Continue, "Continue", "Carries on beside the group before it when there is room."),
            new GroupRuleOption(GroupPlacementRule.LeftStrip, "Left strip", "Full-height column down the left edge."),
            new GroupRuleOption(GroupPlacementRule.RightStrip, "Right strip", "Full-height column down the right edge."),
            new GroupRuleOption(GroupPlacementRule.TopLeft, "Top left", "Pinned to the top-left corner."),
            new GroupRuleOption(GroupPlacementRule.TopRight, "Top right", "Pinned to the top-right corner."),
            new GroupRuleOption(GroupPlacementRule.BottomLeft, "Bottom left", "Pinned to the bottom-left corner."),
            new GroupRuleOption(GroupPlacementRule.BottomRight, "Bottom right", "Pinned to the bottom-right corner.")
        };

        /// <summary>True when the Order tab shows view-type groups (rules and group dragging apply).</summary>
        public bool IsGrouped => EnablePriorityGroups;

        partial void OnEnablePriorityGroupsChanged(bool value)
        {
            OnPropertyChanged(nameof(IsGrouped));
            RebuildOrderLists();
        }

        partial void OnViewOrderModeChanged(ViewOrderMode value) => _lastRunText = string.Empty;

        // ── Master order ────────────────────────────────────────────────

        /// <summary>
        /// Brings <see cref="_viewOrder"/> in line with the loaded views: keeps the order of views still on the
        /// sheet, and adds new ones at the end in reading order (top row first, left to right).
        /// </summary>
        private void SyncViewOrder()
        {
            var present = new HashSet<long>(Views.Select(v => v.ViewportId.Value));
            _viewOrder.RemoveAll(id => !present.Contains(id));

            var known = new HashSet<long>(_viewOrder);
            var fresh = Views.Where(v => !known.Contains(v.ViewportId.Value)).ToList();
            if (fresh.Count == 0)
                return;

            const double MmToFeet = 1.0 / 304.8;
            var reading = OrderLayout.ReadingOrder(
                fresh.Select(v => (v.CurrentCenter.X, v.CurrentCenter.Y)).ToList(),
                Math.Max(0, RowToleranceMm) * MmToFeet);
            _viewOrder.AddRange(reading.Select(i => fresh[i].ViewportId.Value));
        }

        /// <summary>Position of a view in the master order (views not in it sort last).</summary>
        private int OrderIndex(ViewOnSheetItem item)
        {
            int i = _viewOrder.IndexOf(item.ViewportId.Value);
            return i < 0 ? int.MaxValue : i;
        }

        /// <summary>The ticked, listed views in the active order — what Run and the preview pack.</summary>
        private List<ViewOnSheetItem> OrderedTicked()
        {
            var ticked = Views.Where(v => TypeIsVisible(v.ViewType) && v.IsChecked);
            return ViewOrderMode switch
            {
                ViewOrderMode.BubbleNumber => ticked.OrderBy(BubbleNumberKey).ThenBy(OrderIndex).ToList(),
                ViewOrderMode.ReadingOrder => ticked.OrderBy(ReadingOrderKey).ThenBy(OrderIndex).ToList(),
                _ => ticked.OrderBy(OrderIndex).ToList()
            };
        }

        /// <summary>Sort key: detail (bubble) number parsed as int, then as string.</summary>
        private static (int Num, string Text) BubbleNumberKey(ViewOnSheetItem item)
        {
            var dn = item.DetailNumber;
            if (string.IsNullOrWhiteSpace(dn))
                return (int.MaxValue, string.Empty);
            return int.TryParse(dn, out int n) ? (n, dn) : (int.MaxValue, dn);
        }

        /// <summary>Sort key: position on the sheet — top to bottom, left to right.</summary>
        private static (double NegY, double X) ReadingOrderKey(ViewOnSheetItem item) =>
            (-item.CurrentCenter.Y, item.CurrentCenter.X);

        /// <summary>
        /// Refills every group's view list and the rows the Order tab shows, then asks for a preview redraw.
        /// Called after a load, a tick, a type-filter change, a move, a preset or the grouping switch.
        /// </summary>
        private void RebuildOrderLists()
        {
            var ticked = OrderedTicked();

            Refill(_allViewsRow.Views, ticked);
            foreach (var row in PriorityGroups)
                Refill(row.Views, ticked.Where(v => v.ViewType == row.ViewType));

            var shown = EnablePriorityGroups
                ? PriorityGroups.Where(r => r.Views.Count > 0).ToList()
                : new List<PriorityGroupRow> { _allViewsRow };

            if (!shown.SequenceEqual(OrderGroups))
                OrderGroups = new ObservableCollection<PriorityGroupRow>(shown);

            OrderVersion++;
        }

        private static void Refill(ObservableCollection<ViewOnSheetItem> target, IEnumerable<ViewOnSheetItem> items)
        {
            var list = items.ToList();
            if (list.SequenceEqual(target))
                return;
            target.Clear();
            foreach (var i in list)
                target.Add(i);
        }

        /// <summary>
        /// The groups handed to the packer: null when grouping is off (one group, in the master order),
        /// otherwise every group with ticked views, in rank order, with its rule.
        /// </summary>
        private List<PackGroupSpec>? BuildGroupSpecs()
        {
            if (!EnablePriorityGroups)
                return null;
            return PriorityGroups
                .Where(r => r.Views.Count > 0)
                .Select(r => new PackGroupSpec(r.DisplayName, r.Views.ToList(), r.Rule))
                .ToList();
        }

        // ── Groups ──────────────────────────────────────────────────────

        private void HookRow(PriorityGroupRow row) => row.PropertyChanged += OnGroupRowPropertyChanged;

        private void UnhookRow(PriorityGroupRow row) => row.PropertyChanged -= OnGroupRowPropertyChanged;

        private void OnGroupRowPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(PriorityGroupRow.Rule) || sender is not PriorityGroupRow row || row.IsAllViews)
                return;
            _savedRules[row.ViewType] = row.Rule;
            _lastRunText = string.Empty;
            OrderVersion++;
        }

        /// <summary>Drag and drop: puts <paramref name="source"/> where <paramref name="target"/> is in the group order.</summary>
        public void MoveGroup(PriorityGroupRow source, PriorityGroupRow target)
        {
            if (source == null || target == null || source.IsAllViews || target.IsAllViews)
                return;
            if (OrderLayout.MoveTo(PriorityGroups, source, target))
            {
                _lastRunText = string.Empty;
                RebuildOrderLists();
            }
        }

        [RelayCommand]
        private void MovePriorityGroupUp(PriorityGroupRow row)
        {
            int idx = row == null ? -1 : OrderGroups.IndexOf(row);
            if (idx > 0)
                MoveGroup(row!, OrderGroups[idx - 1]);
        }

        [RelayCommand]
        private void MovePriorityGroupDown(PriorityGroupRow row)
        {
            int idx = row == null ? -1 : OrderGroups.IndexOf(row);
            if (idx >= 0 && idx < OrderGroups.Count - 1)
                MoveGroup(row!, OrderGroups[idx + 1]);
        }

        // ── Views ───────────────────────────────────────────────────────

        /// <summary>
        /// Drag and drop: puts <paramref name="source"/> where <paramref name="target"/> is in the view order.
        /// With grouping on, a view stays in its own view-type group; a drop on a view of another type is ignored.
        /// </summary>
        /// <returns>False when nothing moved.</returns>
        public bool MoveView(ViewOnSheetItem source, ViewOnSheetItem target)
        {
            if (source == null || target == null || ReferenceEquals(source, target))
                return false;
            if (EnablePriorityGroups && source.ViewType != target.ViewType)
            {
                Log.Add(new LogEntry(LogLevel.Info,
                    $"'{source.ViewName}' stays with the {FriendlyViewTypeName(source.ViewType)}. Drag the group to move the whole group."));
                return false;
            }

            if (!OrderLayout.MoveTo(_viewOrder, source.ViewportId.Value, target.ViewportId.Value))
                return false;
            _lastRunText = string.Empty;
            RebuildOrderLists();
            return true;
        }

        private PriorityGroupRow? RowOf(ViewOnSheetItem item) => OrderGroups.FirstOrDefault(r => r.Views.Contains(item));

        [RelayCommand]
        private void MoveViewUp(ViewOnSheetItem item)
        {
            var list = item == null ? null : RowOf(item)?.Views;
            int idx = list?.IndexOf(item!) ?? -1;
            if (idx > 0)
                MoveView(item!, list![idx - 1]);
        }

        [RelayCommand]
        private void MoveViewDown(ViewOnSheetItem item)
        {
            var list = item == null ? null : RowOf(item)?.Views;
            int idx = list?.IndexOf(item!) ?? -1;
            if (idx >= 0 && idx < list!.Count - 1)
                MoveView(item!, list[idx + 1]);
        }

        /// <summary>Puts the views back in the sheet's current reading order (top row first, left to right).</summary>
        [RelayCommand]
        private void ResetViewOrder()
        {
            _viewOrder.Clear();
            SyncViewOrder();
            _lastRunText = string.Empty;
            RebuildOrderLists();
            Log.Add(new LogEntry(LogLevel.Info, "View order reset to the sheet's reading order."));
        }

        // ── Presets ─────────────────────────────────────────────────────

        private bool CanSavePreset() => !string.IsNullOrWhiteSpace(NewPresetName);

        /// <summary>Saves the current grouping, order mode, group order and rules, and view order under the typed name.</summary>
        [RelayCommand(CanExecute = nameof(CanSavePreset))]
        private void SavePreset()
        {
            string name = NewPresetName.Trim();
            var byId = Views.ToDictionary(v => v.ViewportId.Value);
            var preset = new OrderPreset
            {
                Name = name,
                GroupByViewType = EnablePriorityGroups,
                ViewOrderMode = ViewOrderMode,
                Groups = PriorityGroups.Select(r => new GroupRuleEntry { ViewType = r.ViewType.ToString(), Rule = r.Rule }).ToList(),
                ViewOrder = _viewOrder.Where(byId.ContainsKey).Select(id => byId[id].ViewName).ToList()
            };

            var existing = Presets.FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
            if (existing != null)
                Presets[Presets.IndexOf(existing)] = preset;
            else
                Presets.Add(preset);

            SelectedPreset = preset;
            NewPresetName = string.Empty;
            SaveSettings();
            Log.Add(new LogEntry(LogLevel.Success, existing != null ? $"Preset '{name}' updated." : $"Preset '{name}' saved."));
        }

        private bool HasSelectedPreset() => SelectedPreset != null;

        /// <summary>Applies the picked preset: grouping, order mode, group order and rules, and the view order where names match.</summary>
        [RelayCommand(CanExecute = nameof(HasSelectedPreset))]
        private void ApplyPreset()
        {
            var preset = SelectedPreset;
            if (preset == null)
                return;

            // Group order and rules (types the preset does not list keep their order after the listed ones).
            var rank = new Dictionary<ViewType, int>();
            foreach (var g in preset.Groups ?? new List<GroupRuleEntry>())
            {
                if (!Enum.TryParse(g.ViewType, out ViewType type) || rank.ContainsKey(type))
                    continue;
                rank[type] = rank.Count;
                _savedRules[type] = g.Rule;
            }
            var reordered = PriorityGroups
                .Select((r, i) => (r, i))
                .OrderBy(x => rank.TryGetValue(x.r.ViewType, out int k) ? k : rank.Count + x.i)
                .Select(x => x.r)
                .ToList();
            for (int i = 0; i < reordered.Count; i++)
            {
                int from = PriorityGroups.IndexOf(reordered[i]);
                if (from != i)
                    PriorityGroups.Move(from, i);
                if (_savedRules.TryGetValue(reordered[i].ViewType, out var rule))
                    reordered[i].Rule = rule;
            }

            // View order by name.
            var byId = Views.ToDictionary(v => v.ViewportId.Value);
            var ids = _viewOrder.Where(byId.ContainsKey).ToList();
            var order = OrderLayout.ApplySavedOrder(ids.Select(id => byId[id].ViewName).ToList(), preset.ViewOrder ?? new List<string>());
            var newOrder = order.Select(i => ids[i]).ToList();
            _viewOrder.Clear();
            _viewOrder.AddRange(newOrder);

            ViewOrderMode = preset.ViewOrderMode;
            EnablePriorityGroups = preset.GroupByViewType;
            _lastRunText = string.Empty;
            RebuildOrderLists();

            int matched = ids.Count(id => (preset.ViewOrder ?? new List<string>()).Contains(byId[id].ViewName));
            Log.Add(new LogEntry(LogLevel.Info, $"Preset '{preset.Name}' applied — {matched} of {ids.Count} view(s) matched by name."));
        }

        /// <summary>Deletes the picked preset.</summary>
        [RelayCommand(CanExecute = nameof(HasSelectedPreset))]
        private void DeletePreset()
        {
            var preset = SelectedPreset;
            if (preset == null)
                return;
            Presets.Remove(preset);
            SelectedPreset = null;
            SaveSettings();
            Log.Add(new LogEntry(LogLevel.Info, $"Preset '{preset.Name}' deleted."));
        }

        // ── Settings ────────────────────────────────────────────────────

        /// <summary>Applies the V031 fields of a loaded settings object.</summary>
        private void LoadOrderSettings(SheetAutoRearrangeSettings saved)
        {
            ViewOrderMode = Enum.IsDefined(typeof(ViewOrderMode), saved.ViewOrderMode) ? saved.ViewOrderMode : ViewOrderMode.BestFit;

            _savedRules.Clear();
            foreach (var entry in saved.GroupRules ?? new List<GroupRuleEntry>())
                if (Enum.TryParse(entry.ViewType, out ViewType type) && Enum.IsDefined(typeof(GroupPlacementRule), entry.Rule))
                    _savedRules[type] = entry.Rule;

            Presets = new ObservableCollection<OrderPreset>((saved.Presets ?? new List<OrderPreset>())
                .Where(p => p != null && !string.IsNullOrWhiteSpace(p.Name)));
        }

        /// <summary>Writes the V031 fields into a settings object about to be saved.</summary>
        private void SaveOrderSettings(SheetAutoRearrangeSettings toSave)
        {
            foreach (var row in PriorityGroups)
                _savedRules[row.ViewType] = row.Rule;

            toSave.ViewOrderMode = ViewOrderMode;
            toSave.GroupRules = _savedRules
                .Where(kv => kv.Value != GroupPlacementRule.NewRow)
                .Select(kv => new GroupRuleEntry { ViewType = kv.Key.ToString(), Rule = kv.Value })
                .ToList();
            toSave.Presets = Presets.ToList();
        }
    }
}
