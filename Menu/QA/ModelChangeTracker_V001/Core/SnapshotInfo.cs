using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Revit26_Plugin_Revised.ModelChangeTracker.V001.Core
{
    /// <summary>
    /// Summary of a snapshot file, shown in the snapshot list UI.
    /// </summary>
    public sealed partial class SnapshotInfo : ObservableObject
    {
        /// <summary>Full path to the .sqlite file.</summary>
        public string FilePath { get; set; }

        /// <summary>User-facing name (editable at capture time).</summary>
        public string DisplayName { get; set; }

        /// <summary>Optional free-text notes.</summary>
        public string Notes { get; set; }

        /// <summary>When the snapshot was taken.</summary>
        public DateTime SnapshotDate { get; set; }

        /// <summary>Revit user name at capture time.</summary>
        public string UserName { get; set; }

        /// <summary>"Sheets", "3D View" or "Categories".</summary>
        public string ScopeMode { get; set; }

        /// <summary>Human-readable scope detail (sheet set name, view name, or category list).</summary>
        public string ScopeDetail { get; set; }

        /// <summary>Number of elements captured.</summary>
        public int ElementCount { get; set; }

        /// <summary>Document GUID — used to filter snapshots to the current model.</summary>
        public string ModelGuid { get; set; }

        /// <summary>Whether the snapshot is pinned (protected from deletion).</summary>
        [ObservableProperty] private bool _isPinned;

        /// <summary>File size in bytes.</summary>
        public long FileSize { get; set; }

        /// <summary>Whether this snapshot is marked as the baseline for comparison.</summary>
        [ObservableProperty] private bool _isBaseline;
    }
}
