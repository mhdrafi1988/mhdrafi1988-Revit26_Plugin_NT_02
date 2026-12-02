using System;
using System.Collections.Generic;
using Autodesk.Revit.DB;

namespace Revit26_Plugin_Revised.ModelChangeTracker.V001.Core
{
    /// <summary>
    /// Reads worksharing metadata (last-changed-by, creator, owner) for elements.
    /// </summary>
    public static class WorksharingReader
    {
        /// <summary>
        /// Returns the name of the user who last changed the element, or "N/A" for
        /// non-workshared documents.
        /// </summary>
        public static string GetLastChangedBy(Document doc, ElementId elementId)
        {
            if (!doc.IsWorkshared) return "N/A";

            try
            {
                WorksharingTooltipInfo info = WorksharingUtils.GetWorksharingTooltipInfo(doc, elementId);
                return !string.IsNullOrWhiteSpace(info.LastChangedBy) ? info.LastChangedBy : "Unknown";
            }
            catch
            {
                return "Unknown";
            }
        }

        /// <summary>
        /// Returns the name of the user who originally created the element.
        /// </summary>
        public static string GetCreator(Document doc, ElementId elementId)
        {
            if (!doc.IsWorkshared) return "N/A";

            try
            {
                WorksharingTooltipInfo info = WorksharingUtils.GetWorksharingTooltipInfo(doc, elementId);
                return !string.IsNullOrWhiteSpace(info.Creator) ? info.Creator : "Unknown";
            }
            catch
            {
                return "Unknown";
            }
        }

        /// <summary>
        /// Reads the last-changed-by user for a batch of elements, reporting progress.
        /// </summary>
        public static Dictionary<ElementId, string> GetLastChangedByBatch(
            Document doc, IEnumerable<ElementId> elementIds, Action<int, int> progress)
        {
            var result = new Dictionary<ElementId, string>();
            var ids = new List<ElementId>(elementIds);
            int total = ids.Count;

            for (int i = 0; i < total; i++)
            {
                result[ids[i]] = GetLastChangedBy(doc, ids[i]);
                progress?.Invoke(i + 1, total);
            }

            return result;
        }
    }
}
