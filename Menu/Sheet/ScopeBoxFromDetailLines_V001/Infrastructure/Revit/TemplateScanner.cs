using System;
using System.Collections.Generic;
using Autodesk.Revit.DB;
using Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Models;

namespace Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Infrastructure.Revit
{
    /// <summary>
    /// Reads the scope boxes already in the document. Read-only: safe to call before any
    /// transaction, and called every time the window opens or the user refreshes.
    /// </summary>
    public static class TemplateScanner
    {
        /// <summary>
        /// Every scope box in <paramref name="doc"/>, as templates to copy. A box whose bounding box
        /// cannot be read is skipped and named in <paramref name="warnings"/>.
        /// </summary>
        public static List<ScopeBoxTemplate> Scan(Document doc, out List<string> warnings)
        {
            var templates = new List<ScopeBoxTemplate>();
            warnings = new List<string>();

            if (doc == null) return templates;

            var collector = new FilteredElementCollector(doc)
                .OfCategory(BuiltInCategory.OST_VolumeOfInterest)
                .WhereElementIsNotElementType();

            foreach (Element el in collector)
            {
                BoundingBoxXYZ bb = null;
                try
                {
                    bb = el.get_BoundingBox(null);
                }
                catch (Exception ex)
                {
                    warnings.Add($"Scope box \"{el.Name}\" (id {el.Id.Value}): bounding box could not be read ({ex.Message}).");
                    continue;
                }

                if (bb == null)
                {
                    warnings.Add($"Scope box \"{el.Name}\" (id {el.Id.Value}): no bounding box; skipped.");
                    continue;
                }

                // Min/Max are in the box's own frame; Transform carries its rotation and position.
                // Reading them this way (rather than from world Max − Min) keeps a rotated template's
                // true width and height, which is what the fit check needs.
                Transform t = bb.Transform ?? Transform.Identity;
                double angle = Math.Atan2(t.BasisX.Y, t.BasisX.X);

                XYZ minWorld = t.OfPoint(bb.Min);
                XYZ maxWorld = t.OfPoint(bb.Max);
                var centre = new Pt2((minWorld.X + maxWorld.X) / 2.0, (minWorld.Y + maxWorld.Y) / 2.0);

                templates.Add(new ScopeBoxTemplate(
                    el.Id.Value,
                    el.Name ?? string.Empty,
                    centre,
                    angle,
                    Math.Abs(bb.Max.X - bb.Min.X),
                    Math.Abs(bb.Max.Y - bb.Min.Y),
                    Math.Abs(bb.Max.Z - bb.Min.Z)));
            }

            templates.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
            return templates;
        }

        /// <summary>Names of every scope box in the document, so proposed names stay unique.</summary>
        public static List<string> ExistingNames(Document doc)
        {
            var names = new List<string>();
            if (doc == null) return names;

            var collector = new FilteredElementCollector(doc)
                .OfCategory(BuiltInCategory.OST_VolumeOfInterest)
                .WhereElementIsNotElementType();

            foreach (Element el in collector)
                if (!string.IsNullOrEmpty(el.Name))
                    names.Add(el.Name);

            return names;
        }
    }
}
