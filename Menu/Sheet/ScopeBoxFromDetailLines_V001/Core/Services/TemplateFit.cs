using System;
using System.Collections.Generic;
using Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Geometry;
using Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Models;

namespace Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Services
{
    /// <summary>
    /// Compares a template's size with the area the user set out. The Revit API cannot resize a
    /// scope box, so this is the whole of the tool's answer to "is this box big enough?".
    /// </summary>
    public static class TemplateFit
    {
        /// <summary>
        /// How <paramref name="template"/> covers <paramref name="target"/>, with the template's
        /// longer plan side placed along the target's long axis.
        /// </summary>
        public static FitResult Evaluate(TargetFrame target, ScopeBoxTemplate template)
        {
            if (target == null || template == null) return null;

            bool swapped = RotationNormalizer.ShouldSwapAxes(template);
            double along = swapped ? template.SizeY : template.SizeX;
            double across = swapped ? template.SizeX : template.SizeY;

            return new FitResult(
                Units.ToMm(target.ExtentAlong - along),
                Units.ToMm(target.ExtentAcross - across),
                Units.ToMm((along - target.ExtentAlong) / 2.0),
                Units.ToMm((across - target.ExtentAcross) / 2.0),
                swapped);
        }

        /// <summary>
        /// The smallest template that covers <paramref name="target"/>, or null when none does.
        /// Smallest covering is preferred over closest by area: it is the one that never loses any
        /// of the setting-out, and it wastes the least sheet.
        /// </summary>
        public static ScopeBoxTemplate RecommendSmallestCovering(IEnumerable<ScopeBoxTemplate> templates,
            TargetFrame target)
        {
            if (templates == null || target == null) return null;

            ScopeBoxTemplate best = null;
            double bestArea = double.MaxValue;

            foreach (ScopeBoxTemplate candidate in templates)
            {
                FitResult fit = Evaluate(target, candidate);
                if (fit == null || !fit.Fits) continue;

                double area = candidate.PlanArea;
                if (area < bestArea)
                {
                    bestArea = area;
                    best = candidate;
                }
            }

            return best;
        }

        /// <summary>
        /// The largest target extent the given templates can cover, in mm, for the message shown
        /// when nothing fits. Returns 0 when there are no templates.
        /// </summary>
        public static double LargestCoverableAlongMm(IEnumerable<ScopeBoxTemplate> templates)
        {
            double best = 0.0;
            if (templates == null) return best;

            foreach (ScopeBoxTemplate t in templates)
                best = Math.Max(best, Units.ToMm(t.LongSide));

            return best;
        }
    }
}
