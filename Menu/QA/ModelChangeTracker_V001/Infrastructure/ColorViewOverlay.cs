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
        /// </summary>
        public static void Apply(Document doc, View view, IReadOnlyList<ChangeRow> changes)
        {
            if (doc == null || view == null || changes == null || changes.Count == 0)
                return;

            var grouped = changes
                .GroupBy(c => c.ElementId)
                .ToDictionary(g => g.Key, g => g.First().ChangeType);

            using var tx = new Transaction(doc, "MCT: Color View");
            tx.Start();

            foreach (var kvp in grouped)
            {
                var elemId = new ElementId(kvp.Key);
                if (doc.GetElement(elemId) == null) continue;

                Color color = kvp.Value == MctChangeType.Added ? GreenColor : RedColor;
                var ogs = new OverrideGraphicSettings();
                ogs.SetProjectionLineColor(color);
                ogs.SetProjectionLineWeight(4);
                ogs.SetSurfaceForegroundPatternColor(color);

                view.SetElementOverrides(elemId, ogs);
            }

            tx.Commit();
        }

        /// <summary>
        /// Removes color overrides previously applied to changed elements.
        /// Must be called inside an API context (creates its own Transaction).
        /// </summary>
        public static void Remove(Document doc, View view, IReadOnlyList<ChangeRow> changes)
        {
            if (doc == null || view == null || changes == null || changes.Count == 0)
                return;

            var elementIds = changes
                .Select(c => c.ElementId)
                .Distinct()
                .ToList();

            using var tx = new Transaction(doc, "MCT: Clear Color View");
            tx.Start();

            foreach (long eid in elementIds)
            {
                var elemId = new ElementId(eid);
                if (doc.GetElement(elemId) == null) continue;

                view.SetElementOverrides(elemId, new OverrideGraphicSettings());
            }

            tx.Commit();
        }
    }
}
