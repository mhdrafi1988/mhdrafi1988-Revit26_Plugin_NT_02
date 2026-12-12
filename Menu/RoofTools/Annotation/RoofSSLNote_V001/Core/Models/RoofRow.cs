using Autodesk.Revit.DB;
using CommunityToolkit.Mvvm.ComponentModel;
using System;

namespace Revit26_Plugin_Revised.RoofSSLNote.V001.Core.Models
{
    /// <summary>Placement position for the text note relative to the roof bounding box.</summary>
    public enum PlacementPosition
    {
        /// <summary>60% X / 40% Y offset inside the bounding box.</summary>
        Centre,
        /// <summary>Near the top-right corner of the bounding box.</summary>
        TopRight,
        /// <summary>Near the bottom-left corner of the bounding box.</summary>
        BottomLeft,
        /// <summary>Near the bottom-right corner of the bounding box.</summary>
        BottomRight
    }

    /// <summary>One row in the Roof SSL Note data grid.</summary>
    public partial class RoofRow : ObservableObject
    {
        /// <summary>Revit element id of the roof.</summary>
        public ElementId RoofId { get; init; }

        /// <summary>Roof type name.</summary>
        public string RoofType { get; init; }

        /// <summary>Roof area in square metres.</summary>
        public double AreaSqm { get; init; }

        /// <summary>Structural Slab Level (bottom elevation from survey point) in millimetres.</summary>
        public double SslMm { get; init; }

        /// <summary>Revit element id of the floor directly underneath, or <see cref="ElementId.InvalidElementId"/> when none found.</summary>
        public ElementId FloorId { get; init; }

        /// <summary>Floor type name, or "—" when no floor found.</summary>
        public string FloorType { get; init; }

        /// <summary>Top elevation of the floor below (from survey point) in millimetres, or null when no floor found.</summary>
        public double? FloorTopMm { get; init; }

        /// <summary>SSL minus floor top elevation in millimetres, or null when no floor found.</summary>
        public double? DifferenceMm { get; init; }

        [ObservableProperty]
        private bool _isSelected = true;

        [ObservableProperty]
        private PlacementPosition _placement = PlacementPosition.Centre;

        /// <summary>Roof area formatted to 2 decimal places.</summary>
        public string AreaDisplay => AreaSqm.ToString("N2");

        /// <summary>SSL formatted to 1 decimal place.</summary>
        public string SslDisplay => SslMm.ToString("N1");

        /// <summary>Floor top elevation formatted, or "—".</summary>
        public string FloorTopDisplay => FloorTopMm.HasValue ? FloorTopMm.Value.ToString("N1") : "—";

        /// <summary>Difference formatted, or "—".</summary>
        public string DifferenceDisplay => DifferenceMm.HasValue ? DifferenceMm.Value.ToString("N1") : "—";

        /// <summary>Roof element id as a string for display.</summary>
        public string RoofIdDisplay => RoofId?.ToString() ?? "—";

        /// <summary>Floor element id as a string for display.</summary>
        public string FloorIdDisplay => FloorId != null && FloorId != ElementId.InvalidElementId
            ? FloorId.ToString() : "—";
    }
}
