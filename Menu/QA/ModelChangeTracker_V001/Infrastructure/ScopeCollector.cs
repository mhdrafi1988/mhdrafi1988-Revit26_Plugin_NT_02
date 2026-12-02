using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using Revit26_Plugin_Revised.ModelChangeTracker.V001.Core;

namespace Revit26_Plugin_Revised.ModelChangeTracker.V001.Infrastructure
{
    /// <summary>
    /// Collects element ids from the model based on the selected scope mode.
    /// </summary>
    public static class ScopeCollector
    {
        private static readonly HashSet<BuiltInCategory> ExcludedBics = new()
        {
            BuiltInCategory.OST_Cameras,
            BuiltInCategory.OST_ProjectInformation,
            BuiltInCategory.OST_ProjectBasePoint,
            BuiltInCategory.OST_SharedBasePoint,
            BuiltInCategory.OST_RvtLinks,
            BuiltInCategory.OST_Viewers,
            BuiltInCategory.OST_ElevationMarks
        };
        /// <summary>
        /// Collects elements visible on the given sheets (from their placed viewports).
        /// Also includes the sheet element itself and any revision clouds on the sheet.
        /// </summary>
        public static List<ElementId> CollectFromSheets(Document doc, IEnumerable<ViewSheet> sheets)
        {
            var ids = new HashSet<ElementId>();

            foreach (ViewSheet sheet in sheets)
            {
                ids.Add(sheet.Id);

                // Revision clouds on the sheet
                var clouds = new FilteredElementCollector(doc, sheet.Id)
                    .OfClass(typeof(RevisionCloud))
                    .ToElementIds();
                foreach (ElementId id in clouds) ids.Add(id);

                // Elements from each viewport's view
                foreach (ElementId vpId in sheet.GetAllViewports())
                {
                    if (doc.GetElement(vpId) is Viewport vp)
                    {
                        ElementId viewId = vp.ViewId;
                        CollectFromView(doc, viewId, ids);
                    }
                }
            }

            return ids.ToList();
        }

        /// <summary>
        /// Collects all visible elements in a 3D view.
        /// </summary>
        public static List<ElementId> CollectFrom3DView(Document doc, ElementId view3DId)
        {
            var ids = new HashSet<ElementId>();
            CollectFromView(doc, view3DId, ids);
            return ids.ToList();
        }

        /// <summary>
        /// Collects all elements of the given categories from the entire model.
        /// </summary>
        public static List<ElementId> CollectFromCategories(Document doc, IEnumerable<BuiltInCategory> categories)
        {
            var ids = new HashSet<ElementId>();
            var catList = categories.ToList();

            if (catList.Count == 0) return ids.ToList();

            var filter = new ElementMulticategoryFilter(catList);
            var collector = new FilteredElementCollector(doc)
                .WherePasses(filter)
                .WhereElementIsNotElementType();

            foreach (Element elem in collector)
            {
                if (ElementClassifier.Classify(elem) != ElementClass.Excluded)
                    ids.Add(elem.Id);
            }

            return ids.ToList();
        }

        /// <summary>
        /// Returns all visible categories in the document as BuiltInCategory values.
        /// </summary>
        public static List<(BuiltInCategory Bic, string Name)> GetModelCategories(Document doc)
        {
            var result = new List<(BuiltInCategory, string)>();
            var seen = new HashSet<long>();

            foreach (Category cat in doc.Settings.Categories)
            {
                if (cat.CategoryType != CategoryType.Model && cat.CategoryType != CategoryType.Annotation)
                    continue;

                long id = cat.Id.Value;
                if (!seen.Add(id)) continue;

                var bic = (BuiltInCategory)id;
                if (ExcludedBics.Contains(bic))
                    continue;

                result.Add((bic, cat.Name));
            }

            result.Sort((a, b) => string.Compare(a.Item2, b.Item2, System.StringComparison.OrdinalIgnoreCase));
            return result;
        }

        private static void CollectFromView(Document doc, ElementId viewId, HashSet<ElementId> ids)
        {
            var collector = new FilteredElementCollector(doc, viewId)
                .WhereElementIsNotElementType();

            foreach (Element elem in collector)
            {
                if (ElementClassifier.Classify(elem) != ElementClass.Excluded)
                    ids.Add(elem.Id);
            }
        }
    }
}
