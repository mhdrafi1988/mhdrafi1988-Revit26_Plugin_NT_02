using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using Revit26_Plugin_Revised.RoofIsolated3DViews.V001.Core.Services;

namespace Revit26_Plugin_Revised.RoofIsolated3DViews.V001.Infrastructure.Revit
{
    /// <summary>Reads bounding box and sketch edges from a roof element.</summary>
    public static class RoofBoundsReader
    {
        private const double MmPerFoot = 304.8;

        /// <summary>
        /// Gets the roof's axis-aligned bounding box. Returns null when the element has no geometry.
        /// </summary>
        public static BoundingBoxXYZ? GetBounds(Document doc, long elementId)
        {
            Element el = doc.GetElement(new ElementId(elementId));
            return el?.get_BoundingBox(null);
        }

        /// <summary>
        /// Extracts the sketch profile points (plan XY projection) of a RoofBase.
        /// Returns an empty list when the roof has no sketch.
        /// </summary>
        public static List<RoofEdgeAnalyzer.Pt2> GetSketchPoints(Document doc, long elementId)
        {
            var pts = new List<RoofEdgeAnalyzer.Pt2>();
            Element el = doc.GetElement(new ElementId(elementId));
            if (el is not FootPrintRoof roof) return pts;

            try
            {
                ModelCurveArrArray profiles = roof.GetProfiles();
                if (profiles == null || profiles.Size == 0) return pts;

                // Use the outer loop (first profile).
                ModelCurveArray outerLoop = profiles.get_Item(0);
                foreach (ModelCurve mc in outerLoop)
                {
                    Curve curve = mc.GeometryCurve;
                    IList<XYZ> tessPoints = curve.Tessellate();
                    // Add all but the last (which duplicates the next segment's start).
                    for (int i = 0; i < tessPoints.Count - 1; i++)
                        pts.Add(new RoofEdgeAnalyzer.Pt2(tessPoints[i].X, tessPoints[i].Y));
                }
            }
            catch
            {
                // In-place families, curtain roofs etc. may not have a sketch.
            }

            return pts;
        }

        /// <summary>Gets the level name for a roof, or "Unknown" when unavailable.</summary>
        public static string GetLevelName(Document doc, RoofBase roof)
        {
            Parameter? lp = roof.get_Parameter(BuiltInParameter.ROOF_BASE_LEVEL_PARAM);
            if (lp != null)
            {
                ElementId levelId = lp.AsElementId();
                if (levelId != null && levelId.Value != ElementId.InvalidElementId.Value)
                {
                    Element level = doc.GetElement(levelId);
                    if (level != null) return level.Name;
                }
            }
            return "Unknown";
        }

        /// <summary>Gets roof type and family name.</summary>
        public static (string typeName, string familyName) GetRoofTypeInfo(RoofBase roof)
        {
            if (roof.RoofType is RoofType rt)
                return (rt.Name, rt.FamilyName);
            return (roof.Name, string.Empty);
        }

        /// <summary>Collects all existing 3D view names (for unique naming).</summary>
        public static HashSet<string> ExistingViewNames(Document doc)
        {
            return new FilteredElementCollector(doc)
                .OfClass(typeof(View))
                .Cast<View>()
                .Select(v => v.Name)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>Gets the document's 3D view types.</summary>
        public static List<(long id, string name)> ViewTypes(Document doc)
            => new FilteredElementCollector(doc)
                .OfClass(typeof(ViewFamilyType))
                .Cast<ViewFamilyType>()
                .Where(t => t.ViewFamily == ViewFamily.ThreeDimensional)
                .OrderBy(t => t.Name, StringComparer.CurrentCultureIgnoreCase)
                .Select(t => (t.Id.Value, t.Name))
                .ToList();

        /// <summary>Gets the document's 3D view templates, with a "&lt;None&gt;" entry first.</summary>
        public static List<(long id, string name)> Templates(Document doc)
        {
            var list = new List<(long id, string name)> { (-1, "<None>") };
            list.AddRange(new FilteredElementCollector(doc)
                .OfClass(typeof(View3D))
                .Cast<View3D>()
                .Where(v => v.IsTemplate)
                .OrderBy(v => v.Name, StringComparer.CurrentCultureIgnoreCase)
                .Select(v => (v.Id.Value, v.Name)));
            return list;
        }
    }
}
