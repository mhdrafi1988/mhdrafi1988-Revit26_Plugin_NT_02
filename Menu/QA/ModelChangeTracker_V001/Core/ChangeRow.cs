using CommunityToolkit.Mvvm.ComponentModel;

namespace Revit26_Plugin_Revised.ModelChangeTracker.V001.Core
{
    /// <summary>
    /// Type of change detected between baseline and current state.
    /// </summary>
    public enum ChangeType
    {
        Added,
        Modified,
        Deleted
    }

    /// <summary>
    /// One row in the compare-results DataGrid.
    /// </summary>
    public sealed partial class ChangeRow : ObservableObject
    {
        /// <summary>Stable element identifier.</summary>
        public string UniqueId { get; set; }

        /// <summary>Revit ElementId value.</summary>
        public long ElementId { get; set; }

        /// <summary>Category display name.</summary>
        public string Category { get; set; }

        /// <summary>"Model", "Annotation", "Datum" or "Sheet".</summary>
        public string ElementClass { get; set; }

        /// <summary>Added, Modified or Deleted.</summary>
        public ChangeType ChangeType { get; set; }

        /// <summary>Name of the changed parameter, or null for Added/Deleted.</summary>
        public string ParameterName { get; set; }

        /// <summary>Previous value (baseline).</summary>
        public string OldValue { get; set; }

        /// <summary>Current value.</summary>
        public string NewValue { get; set; }

        /// <summary>User who last changed the element (from worksharing info).</summary>
        public string ChangedBy { get; set; }

        /// <summary>Sheet number the element appears on.</summary>
        public string SheetNumber { get; set; }

        /// <summary>View name the element appears in.</summary>
        public string ViewName { get; set; }

        /// <summary>Whether this row is selected in the DataGrid.</summary>
        [ObservableProperty] private bool _isSelected;

        /// <summary>"Pending" or "Accepted".</summary>
        [ObservableProperty] private string _acceptanceStatus = "Pending";
    }
}
