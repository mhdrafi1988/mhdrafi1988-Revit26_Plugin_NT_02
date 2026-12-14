using System;
using System.Collections.ObjectModel;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Revit26_Plugin_Revised.RefSectionHeadPlacer.V015.Core.Models
{
    /// <summary>Bindable row for Grid 4 — one detected opening in a roof element.
    /// Identity is (RoofId, OpeningId). Each row carries size info and a per-row
    /// drafting-view dropdown whose options come from user-selected sheets.</summary>
    public partial class RoofOpeningRow : ObservableObject
    {
        [ObservableProperty]
        private bool isSelected = true;

        public string RoofTypeName { get; }
        public string OpeningType { get; }
        public string Shape { get; }

        /// <summary>Human-readable size: "⌀ 300" for circular, "600×400" for rectangular.</summary>
        public string SizeDisplay { get; }

        /// <summary>Bounding box dimensions: "W×D×H" in mm.</summary>
        public string BBoxDisplay { get; }

        /// <summary>Diameter in mm for circular openings, 0 for rectangular.</summary>
        public double DiameterMm { get; }

        /// <summary>Radius in mm for circular openings, 0 for rectangular.</summary>
        public double RadiusMm { get; }

        /// <summary>Bounding box width in mm.</summary>
        public double BBoxWidthMm { get; }

        /// <summary>Bounding box depth in mm.</summary>
        public double BBoxDepthMm { get; }

        /// <summary>Bounding box height in mm.</summary>
        public double BBoxHeightMm { get; }

        public ElementId RoofId { get; }
        public ElementId OpeningId { get; }

        /// <summary>Opening centre in host coordinates (feet).</summary>
        public XYZ CentreFeet { get; }

        // ── Per-row drafting-view picker (same pattern as CategoryMappingRow) ──
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(MappedDraftingViewDisplay))]
        private DraftingViewOption mappedDraftingView;

        public string MappedDraftingViewDisplay => MappedDraftingView?.Name ?? "— pick —";

        [ObservableProperty]
        private string searchText = string.Empty;

        partial void OnSearchTextChanged(string value) => ApplyFilter();

        private IReadOnlyList<DraftingViewOption> _availableViews = Array.Empty<DraftingViewOption>();

        public ObservableCollection<DraftingViewOption> FilteredDraftingViews { get; } = new();

        public void SetAvailableDraftingViews(IReadOnlyList<DraftingViewOption> views)
        {
            _availableViews = views ?? Array.Empty<DraftingViewOption>();
            if (string.IsNullOrEmpty(SearchText) || MappedDraftingView == null)
                ApplyFilter();
            else
                ShowFullList();
        }

        private void ApplyFilter()
        {
            var search = SearchText?.Trim() ?? string.Empty;
            ReplaceFiltered(search.Length == 0
                ? _availableViews
                : _availableViews
                    .Where(v => v.Name.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0)
                    .ToList());
        }

        public void ShowFullList() => ReplaceFiltered(_availableViews);

        private void ReplaceFiltered(IReadOnlyList<DraftingViewOption> target)
        {
            if (FilteredDraftingViews.Count == target.Count &&
                FilteredDraftingViews.SequenceEqual(target))
                return;
            FilteredDraftingViews.Clear();
            foreach (var v in target)
                FilteredDraftingViews.Add(v);
        }

        public void RevertSearchTextToPick()
        {
            var pickName = MappedDraftingView?.Name ?? string.Empty;
            if (!string.Equals(SearchText, pickName, StringComparison.Ordinal))
                SearchText = pickName;
            ShowFullList();
        }

        public void SelectDraftingView(DraftingViewOption view)
        {
            MappedDraftingView = view;
            SearchText = view?.Name ?? string.Empty;
            ShowFullList();
        }

        private const double MmPerFoot = 304.8;

        public RoofOpeningRow(
            string roofTypeName, string openingType, bool isCircular,
            double bboxWidthFeet, double bboxDepthFeet, double bboxHeightFeet,
            XYZ centreFeet,
            ElementId roofId, ElementId openingId,
            DraftingViewOption restoredView = null)
        {
            RoofTypeName = roofTypeName;
            OpeningType = openingType;
            RoofId = roofId;
            OpeningId = openingId;
            CentreFeet = centreFeet;

            BBoxWidthMm = bboxWidthFeet * MmPerFoot;
            BBoxDepthMm = bboxDepthFeet * MmPerFoot;
            BBoxHeightMm = bboxHeightFeet * MmPerFoot;
            BBoxDisplay = $"{BBoxWidthMm:F0}×{BBoxDepthMm:F0}×{BBoxHeightMm:F0}";

            if (isCircular)
            {
                Shape = "Circular";
                DiameterMm = Math.Max(BBoxWidthMm, BBoxDepthMm);
                RadiusMm = DiameterMm / 2.0;
                SizeDisplay = $"⌀ {DiameterMm:F0}";
            }
            else
            {
                Shape = "Rectangular";
                DiameterMm = 0;
                RadiusMm = 0;
                SizeDisplay = $"{BBoxWidthMm:F0}×{BBoxDepthMm:F0}";
            }

            if (restoredView != null)
            {
                mappedDraftingView = restoredView;
                searchText = restoredView.Name;
            }
        }
    }
}
