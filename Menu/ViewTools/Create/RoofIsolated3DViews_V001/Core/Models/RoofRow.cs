using CommunityToolkit.Mvvm.ComponentModel;

namespace Revit26_Plugin_Revised.RoofIsolated3DViews.V001.Core.Models
{
    /// <summary>One row in the DataGrid — one roof element.</summary>
    public partial class RoofRow : ObservableObject
    {
        /// <summary>Revit element id.</summary>
        public long ElementId { get; init; }

        /// <summary>Revit UniqueId for safe re-read.</summary>
        public string UniqueId { get; init; } = string.Empty;

        /// <summary>Roof type name (e.g. "Concrete 200mm").</summary>
        public string RoofTypeName { get; init; } = string.Empty;

        /// <summary>Roof family name (e.g. "Basic Roof").</summary>
        public string RoofFamilyName { get; init; } = string.Empty;

        /// <summary>Associated level name.</summary>
        public string LevelName { get; init; } = string.Empty;

        /// <summary>Longest boundary edge in mm (0 when the sketch is unavailable).</summary>
        public double LongestEdgeMm { get; init; }

        /// <summary>1-based row index.</summary>
        public int Index { get; set; }

        [ObservableProperty]
        private bool _include = true;

        [ObservableProperty]
        private string _previewName = string.Empty;

        [ObservableProperty]
        private string _status = string.Empty;
    }
}
