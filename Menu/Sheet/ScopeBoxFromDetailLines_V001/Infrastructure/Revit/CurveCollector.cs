using System.Collections.Generic;
using Autodesk.Revit.DB;
using Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Models;

namespace Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Infrastructure.Revit
{
    /// <summary>
    /// Turns picked Revit references into the Revit-free <see cref="CurveSegment"/> the Core works
    /// with. Arcs are reported and dropped: an arc sets out no single direction, so there is no
    /// sensible rotation for a box built on one.
    /// </summary>
    public static class CurveCollector
    {
        /// <summary>
        /// Collects the detail lines behind <paramref name="references"/>. Anything that is not a
        /// straight detail line is named in <paramref name="skipped"/> and left out.
        /// </summary>
        public static List<CurveSegment> Collect(Document doc, IEnumerable<Reference> references,
            out List<string> skipped)
        {
            var segments = new List<CurveSegment>();
            skipped = new List<string>();

            if (doc == null || references == null) return segments;

            foreach (Reference reference in references)
            {
                Element el = doc.GetElement(reference);
                if (!(el is DetailCurve curve))
                {
                    skipped.Add($"Id {reference.ElementId.Value}: not a detail line.");
                    continue;
                }

                Curve geometry = curve.GeometryCurve;
                if (geometry == null)
                {
                    skipped.Add($"Id {el.Id.Value}: no geometry.");
                    continue;
                }

                if (!(geometry is Line))
                {
                    skipped.Add($"Id {el.Id.Value}: {geometry.GetType().Name} — only straight detail lines can set out a scope box.");
                    continue;
                }

                XYZ p0 = geometry.GetEndPoint(0);
                XYZ p1 = geometry.GetEndPoint(1);

                segments.Add(new CurveSegment(
                    el.Id.Value,
                    new Pt2(p0.X, p0.Y),
                    new Pt2(p1.X, p1.Y),
                    p0.Z));
            }

            return segments;
        }
    }
}
