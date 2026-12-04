using System;
using System.Collections.Generic;
using Autodesk.Revit.DB;
using Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Models;

namespace Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Infrastructure.Revit
{
    /// <summary>
    /// Crops a view to a picked loop. This is the one path that can follow the setting-out exactly,
    /// at any size and any shape, because <see cref="ViewCropRegionShapeManager.SetCropShape"/> takes
    /// an arbitrary CurveLoop — unlike a scope box, whose extents the API cannot set.
    /// Call inside an open transaction.
    /// </summary>
    public static class ViewCropApplier
    {
        /// <summary>
        /// Sets <paramref name="view"/>'s crop shape to <paramref name="orderedLoop"/> and turns the
        /// crop on. Returns false with <paramref name="error"/> set when the view cannot take a
        /// shaped crop or the loop is not valid for it.
        /// </summary>
        public static bool Apply(View view, IReadOnlyList<CurveSegment> orderedLoop, out string error)
        {
            error = string.Empty;

            if (view == null)
            {
                error = "No view to crop.";
                return false;
            }

            if (orderedLoop == null || orderedLoop.Count < 3)
            {
                error = "Cropping needs a closed loop of at least three lines.";
                return false;
            }

            ViewCropRegionShapeManager manager;
            try
            {
                manager = view.GetCropRegionShapeManager();
            }
            catch (Exception ex)
            {
                error = $"The view's crop manager could not be read: {ex.Message}";
                return false;
            }

            if (manager == null || !manager.CanHaveShape)
            {
                error = $"View \"{view.Name}\" does not allow a non-rectangular crop region.";
                return false;
            }

            CurveLoop loop;
            try
            {
                loop = BuildLoop(orderedLoop);
            }
            catch (Exception ex)
            {
                error = $"The picked lines could not be turned into a crop loop: {ex.Message}";
                return false;
            }

            if (!manager.IsCropRegionShapeValid(loop))
            {
                error = "Revit rejected the loop as a crop shape (it must be a single, planar, " +
                        "non-self-intersecting closed loop).";
                return false;
            }

            manager.SetCropShape(loop);
            view.CropBoxActive = true;
            view.CropBoxVisible = true;
            return true;
        }

        /// <summary>
        /// Builds a closed CurveLoop from the ordered segments, flattened to one elevation — the
        /// crop shape has to be planar, and the picked detail lines all sit in the view's plane.
        /// </summary>
        private static CurveLoop BuildLoop(IReadOnlyList<CurveSegment> ordered)
        {
            double z = ordered[0].Elevation;
            var curves = new List<Curve>();

            for (int i = 0; i < ordered.Count; i++)
            {
                Pt2 a = ordered[i].Start;

                // Chain to the next segment's start, so a gap inside the tolerance is closed by the
                // loop itself rather than leaving an invalid shape.
                Pt2 b = i + 1 < ordered.Count ? ordered[i + 1].Start : ordered[0].Start;

                var p0 = new XYZ(a.X, a.Y, z);
                var p1 = new XYZ(b.X, b.Y, z);

                if (p0.DistanceTo(p1) <= ShortCurveTolerance) continue;
                curves.Add(Line.CreateBound(p0, p1));
            }

            return CurveLoop.Create(curves);
        }

        // Revit's own short-curve tolerance; a shorter edge cannot be a curve at all.
        private const double ShortCurveTolerance = 1.0 / 384.0;
    }
}
