using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace Revit26_Plugin_Revised.ModelChangeTracker.V001.Infrastructure
{
    /// <summary>
    /// Navigates to an element in Revit by opening the correct view, selecting it and zooming.
    /// </summary>
    public static class ViewNavigator
    {
        /// <summary>
        /// Opens a view containing the element, selects it and zooms to fit.
        /// Must be called inside an API context (e.g. ExternalEvent).
        /// </summary>
        public static void SelectAndZoom(UIDocument uiDoc, ElementId elementId)
        {
            if (uiDoc == null || elementId == null || elementId == ElementId.InvalidElementId)
                return;

            Document doc = uiDoc.Document;
            Element elem = doc.GetElement(elementId);
            if (elem == null) return;

            View targetView = FindBestView(doc, elem);
            if (targetView != null)
            {
                uiDoc.ActiveView = targetView;
            }

            uiDoc.Selection.SetElementIds(new List<ElementId> { elementId });
            uiDoc.ShowElements(elementId);
        }

        private static View FindBestView(Document doc, Element elem)
        {
            // If element has an owner view, use that
            if (elem.OwnerViewId != ElementId.InvalidElementId)
            {
                Element ownerView = doc.GetElement(elem.OwnerViewId);
                if (ownerView is View v && v.CanBePrinted)
                    return v;
            }

            // For model elements, try the active view first
            UIDocument uiDoc = new UIDocument(doc);
            View activeView = uiDoc.ActiveView;
            if (activeView != null && IsElementVisibleInView(doc, elem.Id, activeView))
                return activeView;

            // Fall back to any open plan or 3D view
            var views = new FilteredElementCollector(doc)
                .OfClass(typeof(View))
                .Cast<View>()
                .Where(v => !v.IsTemplate && v.CanBePrinted)
                .Where(v => v.ViewType == ViewType.ThreeD || v.ViewType == ViewType.FloorPlan)
                .ToList();

            foreach (View v in views)
            {
                if (IsElementVisibleInView(doc, elem.Id, v))
                    return v;
            }

            return null;
        }

        private static bool IsElementVisibleInView(Document doc, ElementId elemId, View view)
        {
            try
            {
                var collector = new FilteredElementCollector(doc, view.Id);
                return collector.WhereElementIsNotElementType()
                    .Any(e => e.Id == elemId);
            }
            catch
            {
                return false;
            }
        }
    }
}
