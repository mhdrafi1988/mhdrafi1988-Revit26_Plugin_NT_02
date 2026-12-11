using Autodesk.Revit.DB;
using System.Collections.Generic;
using System.Linq;

namespace Revit26_Plugin_Revised.SectionRoofDetailLines.V004.Core.Services
{
    /// <summary>
    /// Nudges an annotation's target position away from existing annotations in a view
    /// until no overlap remains, or until the maximum number of nudges is reached.
    /// </summary>
    public static class AnnotationNudger
    {
        private static readonly BuiltInCategory[] AnnotationCategories =
        {
            BuiltInCategory.OST_TextNotes,
            BuiltInCategory.OST_FilledRegion,
            BuiltInCategory.OST_Dimensions,
            BuiltInCategory.OST_Tags,
            BuiltInCategory.OST_DetailComponents
        };

        /// <summary>
        /// Finds a clear position for an annotation by shifting <paramref name="targetBox"/>
        /// along <paramref name="nudgeDirection"/> until it does not overlap any existing
        /// annotation element. Returns the cumulative offset applied (<see cref="XYZ.Zero"/>
        /// if no nudge was needed or the maximum was reached).
        /// </summary>
        public static XYZ FindClearPosition(
            Document doc, View view, Outline targetBox,
            XYZ nudgeDirection, double nudgeStepFeet, int maxNudges)
        {
            if (doc == null || view == null || targetBox == null || nudgeDirection == null)
                return XYZ.Zero;

            XYZ offset = XYZ.Zero;
            Outline current = targetBox;

            for (int i = 0; i < maxNudges; i++)
            {
                if (!HasOverlap(doc, view, current))
                    return offset;

                XYZ step = nudgeDirection * nudgeStepFeet;
                offset = offset + step;
                current = new Outline(
                    targetBox.MinimumPoint + offset,
                    targetBox.MaximumPoint + offset);
            }

            return offset;
        }

        private static bool HasOverlap(Document doc, View view, Outline box)
        {
            var filter = new BoundingBoxIntersectsFilter(box);

            foreach (BuiltInCategory cat in AnnotationCategories)
            {
                var collector = new FilteredElementCollector(doc, view.Id)
                    .OfCategory(cat)
                    .WherePasses(filter);
                if (collector.Any())
                    return true;
            }

            return false;
        }
    }
}
