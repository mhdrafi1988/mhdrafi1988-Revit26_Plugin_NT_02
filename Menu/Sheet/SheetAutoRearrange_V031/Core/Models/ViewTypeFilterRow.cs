using Autodesk.Revit.DB;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Revit26_Plugin_Revised.SheetAutoRearrange.V031.Core.Models
{
    /// <summary>
    /// One row in the Types popover: a view type actually found on the active sheet,
    /// with how many views of it are there and whether those views are listed.
    ///
    /// V031.1 NEW. Before this the popover held seven hardcoded checkboxes (Floor Plan,
    /// Section, Elevation, 3D View, Legend, Schedule, Drafting View) — three of them
    /// unticked by default, so legends, schedules and drafting views on a sheet were
    /// silently left out of a Run, and a type outside those seven (area plan, rendering,
    /// walkthrough, panel schedule…) had no row at all. The list is now built from the
    /// view types the sheet really holds, and every detected type starts ticked.
    /// </summary>
    public partial class ViewTypeFilterRow : ObservableObject
    {
        /// <summary>The Revit view type this row stands for.</summary>
        public ViewType ViewType { get; }

        /// <summary>Human-friendly plural label (e.g. "Sections", "Drafting Views").</summary>
        public string DisplayName { get; }

        /// <summary>How many views of this type are on the active sheet.</summary>
        public int Count { get; }

        /// <summary>
        /// Whether views of this type are listed in the grid, previewed and included in a Run.
        /// Starts true for every type detected on the sheet.
        /// </summary>
        [ObservableProperty]
        private bool isSelected = true;

        /// <summary>Creates a row for one detected view type.</summary>
        public ViewTypeFilterRow(ViewType viewType, string displayName, int count, bool isSelected = true)
        {
            ViewType = viewType;
            DisplayName = displayName;
            Count = count;
            this.isSelected = isSelected;
        }
    }
}
