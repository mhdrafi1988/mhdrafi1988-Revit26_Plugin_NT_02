using System;
using System.Collections.Generic;
using Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Models;

namespace Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Geometry
{
    /// <summary>
    /// Turns a closed loop of picked detail lines into one placement target: the oriented bounding
    /// box of the loop, aligned to the loop's longest edge. Aligning to the longest edge (rather
    /// than to model X) is what makes a rotated setting-out produce a rotated box.
    /// </summary>
    public static class LoopTarget
    {
        /// <summary>
        /// The oriented bounding box of <paramref name="orderedLoop"/>, or null when the loop is
        /// empty. The loop does not have to be rectangular; the box covers it.
        /// </summary>
        public static TargetFrame FromOrderedLoop(IReadOnlyList<CurveSegment> orderedLoop)
        {
            if (orderedLoop == null || orderedLoop.Count == 0) return null;

            double angle = DominantAngle(orderedLoop);

            // Project every endpoint into the loop's own frame, then take the extents there.
            double minU = double.MaxValue, maxU = double.MinValue;
            double minV = double.MaxValue, maxV = double.MinValue;

            foreach (CurveSegment seg in orderedLoop)
            {
                foreach (Pt2 p in new[] { seg.Start, seg.End })
                {
                    Pt2 local = p.Rotate(-angle);
                    if (local.X < minU) minU = local.X;
                    if (local.X > maxU) maxU = local.X;
                    if (local.Y < minV) minV = local.Y;
                    if (local.Y > maxV) maxV = local.Y;
                }
            }

            double extentU = maxU - minU;
            double extentV = maxV - minV;
            var centreLocal = new Pt2((minU + maxU) / 2.0, (minV + maxV) / 2.0);
            Pt2 centre = centreLocal.Rotate(angle);

            // The frame's long axis is the longer extent, so ExtentAlong is always the larger one.
            return extentU >= extentV
                ? new TargetFrame(centre, angle, extentU, extentV)
                : new TargetFrame(centre, RotationNormalizer.Normalize(angle + Math.PI / 2.0), extentV, extentU);
        }

        /// <summary>Direction of the loop's longest edge, in radians.</summary>
        private static double DominantAngle(IReadOnlyList<CurveSegment> loop)
        {
            CurveSegment longest = null;
            double best = -1.0;

            foreach (CurveSegment seg in loop)
            {
                double len = seg.Length;
                if (len > best)
                {
                    best = len;
                    longest = seg;
                }
            }

            return longest == null ? 0.0 : RotationNormalizer.Normalize(longest.AngleRadians);
        }
    }
}
