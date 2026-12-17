// =======================================================
// File: PlanOutlineReader.cs
// Namespace: Revit26_Plugin_Revised.Shared.Services
// New in plugin 8.11.0. Reads a slab top face into a PlanOutline. Kept
// apart from PlanOutline so that the outline maths stays free of the
// Revit API and can be unit-tested (Tests/PlanOutline.Tests).
// =======================================================

using System.Collections.Generic;
using Autodesk.Revit.DB;

namespace Revit26_Plugin_Revised.Shared.Services
{
    /// <summary>Turns a Revit face into a <see cref="PlanOutline"/>.</summary>
    public static class PlanOutlineReader
    {
        /// <summary>
        /// Reads a face's outer boundary and opening edges as a plan outline.
        /// Returns null when the face cannot be read, so callers fall back to the Revit face test.
        /// Must be called in a Revit API context.
        /// </summary>
        public static PlanOutline FromFace(Face face)
        {
            if (face == null) return null;
            try
            {
                var rings = new List<IReadOnlyList<(double X, double Y)>>();
                foreach (CurveLoop loop in face.GetEdgesAsCurveLoops())
                {
                    var ring = new List<(double X, double Y)>();
                    foreach (Curve c in loop)
                    {
                        IList<XYZ> pts = c.Tessellate();
                        // Tessellate repeats the previous curve's end point; skip it to keep the ring clean.
                        for (int k = ring.Count == 0 ? 0 : 1; k < pts.Count; k++)
                            ring.Add((pts[k].X, pts[k].Y));
                    }
                    if (ring.Count >= 3) rings.Add(ring);
                }
                var outline = new PlanOutline(rings);
                return outline.IsUsable ? outline : null;
            }
            catch
            {
                return null;
            }
        }
    }
}
