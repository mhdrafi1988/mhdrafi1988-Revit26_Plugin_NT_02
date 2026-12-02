using System;
using System.Collections.Concurrent;
using System.IO;
using Autodesk.Revit.DB;

namespace Revit26_Plugin_Revised.ModelChangeTracker.V001.Infrastructure
{
    /// <summary>
    /// Checks how recently the local model was synchronised with central,
    /// so the compare can warn when worksharing data may be stale.
    /// </summary>
    public static class SyncStalenessChecker
    {
        private static readonly ConcurrentDictionary<string, DateTime> _overrides = new();

        /// <summary>
        /// An explicit override set by the user ("I just synced") or by a snapshot action.
        /// Kept for backward compatibility; prefers the per-document override.
        /// </summary>
        public static DateTime? LastSyncOverride { get; set; }

        /// <summary>
        /// Returns the elapsed time since the last known sync, or null when
        /// the sync time cannot be determined (e.g. ACC cloud models).
        /// </summary>
        public static TimeSpan? GetTimeSinceLastSync(Document doc)
        {
            if (doc == null || !doc.IsWorkshared) return null;

            string docKey = GetDocumentKey(doc);
            if (docKey != null && _overrides.TryGetValue(docKey, out DateTime docOverride))
                return DateTime.UtcNow - docOverride;

            if (LastSyncOverride.HasValue)
                return DateTime.UtcNow - LastSyncOverride.Value;

            try
            {
                ModelPath centralPath = doc.GetWorksharingCentralModelPath();
                if (centralPath == null || centralPath.Empty) return null;
                if (centralPath.CloudPath) return null;

                string localPath = ModelPathUtils.ConvertModelPathToUserVisiblePath(centralPath);
                if (string.IsNullOrEmpty(localPath) || !File.Exists(localPath)) return null;

                DateTime lastWrite = File.GetLastWriteTimeUtc(localPath);
                return DateTime.UtcNow - lastWrite;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Returns a human-readable staleness string such as "2h 15m ago", or null
        /// when the elapsed time is unknown.
        /// </summary>
        public static string FormatStaleness(TimeSpan? elapsed)
        {
            if (!elapsed.HasValue) return null;

            TimeSpan ts = elapsed.Value;
            if (ts.TotalMinutes < 1) return "just now";
            if (ts.TotalMinutes < 60) return $"{(int)ts.TotalMinutes}m ago";
            if (ts.TotalHours < 24) return $"{(int)ts.TotalHours}h {ts.Minutes}m ago";
            return $"{(int)ts.TotalDays}d {ts.Hours}h ago";
        }

        /// <summary>
        /// Returns true when the staleness exceeds the given threshold and the user
        /// should be warned before comparing.
        /// </summary>
        public static bool IsStale(Document doc, int thresholdMinutes)
        {
            TimeSpan? elapsed = GetTimeSinceLastSync(doc);
            return elapsed.HasValue && elapsed.Value.TotalMinutes > thresholdMinutes;
        }

        /// <summary>
        /// Records the current time as the last known sync point.
        /// Call after a successful Sync to Central or when the user confirms they just synced.
        /// </summary>
        public static void MarkSynced()
        {
            LastSyncOverride = DateTime.UtcNow;
        }

        /// <summary>
        /// Records the current time as the last known sync point for a specific document.
        /// </summary>
        public static void MarkSynced(Document doc)
        {
            string key = GetDocumentKey(doc);
            if (key != null)
                _overrides[key] = DateTime.UtcNow;
            else
                LastSyncOverride = DateTime.UtcNow;
        }

        private static string GetDocumentKey(Document doc)
        {
            if (doc == null) return null;
            try
            {
                var cloudPath = doc.GetCloudModelPath();
                if (cloudPath != null) return cloudPath.GetModelGUID().ToString();
            }
            catch { /* not cloud */ }
            return doc.PathName ?? doc.Title;
        }
    }
}
