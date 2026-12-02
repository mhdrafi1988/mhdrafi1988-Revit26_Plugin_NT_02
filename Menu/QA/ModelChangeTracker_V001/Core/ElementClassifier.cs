using System.Collections.Generic;
using Autodesk.Revit.DB;

namespace Revit26_Plugin_Revised.ModelChangeTracker.V001.Core
{
    /// <summary>
    /// Classification of elements into Model / Annotation / Datum / Sheet / Excluded.
    /// </summary>
    public enum ElementClass
    {
        Model,
        Annotation,
        Datum,
        Sheet,
        Excluded
    }

    /// <summary>
    /// Classifies a Revit element by its role in the model.
    /// </summary>
    public static class ElementClassifier
    {
        private static readonly HashSet<BuiltInCategory> DatumCategories = new()
        {
            BuiltInCategory.OST_Grids,
            BuiltInCategory.OST_Levels,
            BuiltInCategory.OST_ReferencePlanes,
            BuiltInCategory.OST_VolumeOfInterest
        };

        private static readonly HashSet<BuiltInCategory> ExcludedCategories = new()
        {
            BuiltInCategory.OST_Cameras,
            BuiltInCategory.OST_SunPath,
            BuiltInCategory.OST_ProjectInformation,
            BuiltInCategory.OST_ProjectBasePoint,
            BuiltInCategory.OST_SharedBasePoint,
            BuiltInCategory.OST_InternalOrigin,
            BuiltInCategory.OST_RvtLinks,
            BuiltInCategory.OST_Viewers,
            BuiltInCategory.OST_ElevationMarks,
            BuiltInCategory.OST_AnalyticalNodes,
            BuiltInCategory.OST_AnalyticalLinks,
            BuiltInCategory.OST_AnalyticalSurfaces
        };

        /// <summary>
        /// Returns the element's class, or <see cref="ElementClass.Excluded"/> for elements
        /// that should be skipped entirely (cameras, analytical, links, etc.).
        /// </summary>
        public static ElementClass Classify(Element element)
        {
            if (element == null)
                return ElementClass.Excluded;

            if (element is ViewSheet)
                return ElementClass.Sheet;

            if (element is RevisionCloud || element is Revision)
                return ElementClass.Sheet;

            BuiltInCategory bic = GetBuiltInCategory(element);

            if (ExcludedCategories.Contains(bic))
                return ElementClass.Excluded;

            if (DatumCategories.Contains(bic))
                return ElementClass.Datum;

            if (element.ViewSpecific)
                return ElementClass.Annotation;

            return ElementClass.Model;
        }

        /// <summary>
        /// Returns the display string for the class ("Model", "Annotation", "Datum", "Sheet").
        /// </summary>
        public static string ClassLabel(ElementClass cls) => cls switch
        {
            ElementClass.Model => "Model",
            ElementClass.Annotation => "Annotation",
            ElementClass.Datum => "Datum",
            ElementClass.Sheet => "Sheet",
            _ => "Excluded"
        };

        private static BuiltInCategory GetBuiltInCategory(Element element)
        {
            Category cat = element.Category;
            if (cat == null)
                return BuiltInCategory.INVALID;

            return (BuiltInCategory)cat.Id.Value;
        }
    }
}
