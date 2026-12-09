using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using Revit26_Plugin_Revised.ModelChangeTracker.V001.Core;
using MctChangeType = Revit26_Plugin_Revised.ModelChangeTracker.V001.Core.ChangeType;

namespace Revit26_Plugin_Revised.ModelChangeTracker.V001.Infrastructure
{
    /// <summary>
    /// Applies and removes color overrides on elements in the active view to highlight changes.
    /// Red = Modified/Deleted, Green = Added.
    /// </summary>
    public static class ColorViewOverlay
    {
        private static readonly Color RedColor = new Color(255, 60, 60);
        private static readonly Color GreenColor = new Color(46, 125, 79);

        /// <summary>
        /// Applies color overrides for changed elements in the given view.
        /// Must be called inside an API context (creates its own Transaction).
        /// Returns the number of elements actually overridden.
        /// </summary>
        public static int Apply(Document doc, View view, IReadOnlyList<ChangeRow> changes)
        {
            if (doc == null || view == null || changes == null || changes.Count == 0)
                return 0;

            var grouped = Resolve(doc, changes);
            if (grouped.Count == 0) return 0;

            using var tx = new Transaction(doc, "MCT: Color View");
            tx.Start();

            foreach (var kvp in grouped)
            {
                Color color = kvp.Value == MctChangeType.Added ? GreenColor : RedColor;
                var ogs = new OverrideGraphicSettings();
                ogs.SetProjectionLineColor(color);
                ogs.SetProjectionLineWeight(4);
                ogs.SetSurfaceForegroundPatternColor(color);

                view.SetElementOverrides(kvp.Key, ogs);
            }

            tx.Commit();
            return grouped.Count;
        }

        /// <summary>
        /// Removes color overrides previously applied to changed elements.
        /// Must be called inside an API context (creates its own Transaction).
        /// Returns the number of elements actually reset.
        /// </summary>
        public static int Remove(Document doc, View view, IReadOnlyList<ChangeRow> changes)
        {
            if (doc == null || view == null || changes == null || changes.Count == 0)
                return 0;

            var grouped = Resolve(doc, changes);
            if (grouped.Count == 0) return 0;

            using var tx = new Transaction(doc, "MCT: Clear Color View");
            tx.Start();

            foreach (ElementId elemId in grouped.Keys)
                view.SetElementOverrides(elemId, new OverrideGraphicSettings());

            tx.Commit();
            return grouped.Count;
        }

        /// <summary>
        /// Maps change rows to elements that exist in <paramref name="doc"/>, preferring the
        /// stable UniqueId over the stored ElementId: when the rows come from two snapshots,
        /// a stored ElementId may now belong to a different element, or to none at all.
        /// </summary>
        private static Dictionary<ElementId, MctChangeType> Resolve(Document doc, IReadOnlyList<ChangeRow> changes)
        {
            var map = new Dictionary<ElementId, MctChangeType>();

            foreach (var row in changes.Where(c => c != null))
            {
                Element elem = null;

                if (!string.IsNullOrEmpty(row.UniqueId))
                {
                    try { elem = doc.GetElement(row.UniqueId); }
                    catch { elem = null; }
                }

                if (elem == null && row.ElementId > 0)
                    elem = doc.GetElement(new ElementId(row.ElementId));

                if (elem == null) continue;

                // First row wins, matching the previous grouping behaviour.
                if (!map.ContainsKey(elem.Id))
                    map[elem.Id] = row.ChangeType;
            }

            return map;
        }
    }
}
