using System.Collections.ObjectModel;
using Autodesk.Revit.DB;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Revit26_Plugin_Revised.SheetAutoRearrange.V031.Core.Models
{
    /// <summary>
    /// One group in the Order tab: a ViewType present among the views on the active sheet (or, when "Group by
    /// view type" is off, the single "All views" row). The row's position in
    /// SheetAutoRearrangeViewModel.PriorityGroups is its placement rank.
    ///
    /// V026: rank only. V031 CHANGE: adds the placement <see cref="Rule"/>, the group's ticked views in the
    /// user's order (<see cref="Views"/>, dragged in the Order tab) and <see cref="IsExpanded"/>.
    /// </summary>
    public partial class PriorityGroupRow : ObservableObject
    {
        /// <summary>The view type of this group (unused for the "All views" row).</summary>
        public ViewType ViewType { get; }

        /// <summary>Human-friendly plural label (e.g. "Sections", "Drafting Views").</summary>
        public string DisplayName { get; }

        /// <summary>V031 NEW — true for the single "All views" row shown when grouping is off.</summary>
        public bool IsAllViews { get; }

        /// <summary>V031 NEW — the group's ticked, listed views, in placement order.</summary>
        public ObservableCollection<ViewOnSheetItem> Views { get; } = new();

        /// <summary>V031 NEW — where the group goes on the sheet. Default NewRow (the V030 behaviour).</summary>
        [ObservableProperty]
        private GroupPlacementRule rule = GroupPlacementRule.NewRow;

        /// <summary>V031 NEW — whether the group's view list is open in the Order tab.</summary>
        [ObservableProperty]
        private bool isExpanded = true;

        /// <summary>Creates a group row.</summary>
        public PriorityGroupRow(ViewType viewType, string displayName, bool isAllViews = false)
        {
            ViewType = viewType;
            DisplayName = displayName;
            IsAllViews = isAllViews;
        }
    }
}
