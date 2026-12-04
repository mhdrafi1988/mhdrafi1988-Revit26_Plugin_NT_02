using System;
using Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Models;

namespace Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Geometry
{
    /// <summary>
    /// Keeps placed boxes the right way up. A scope box is symmetric about both plan axes, so a
    /// rotation and that rotation plus 180° give the same box: angles are folded into
    /// (−90°, 90°] to keep the numbers in the grid readable and the boxes consistent.
    /// </summary>
    public static class RotationNormalizer
    {
        private const double HalfPi = Math.PI / 2.0;

        /// <summary>Folds <paramref name="radians"/> into (−π/2, π/2].</summary>
        public static double Normalize(double radians)
        {
            double a = radians;

            // Bring into (−π, π] first, so a large input does not loop many times below.
            a -= Math.Floor((a + Math.PI) / (2.0 * Math.PI)) * 2.0 * Math.PI;

            while (a > HalfPi) a -= Math.PI;
            while (a <= -HalfPi) a += Math.PI;
            return a;
        }

        /// <summary>
        /// True when the template's longer plan side runs along its own Y axis, so the copy must be
        /// turned a further 90° to put that side along the target.
        /// </summary>
        public static bool ShouldSwapAxes(ScopeBoxTemplate template) =>
            template != null && template.SizeY > template.SizeX;

        /// <summary>
        /// Rotation to apply to a copy of <paramref name="template"/> so its longer plan side runs
        /// along <paramref name="target"/>'s long axis, in radians, folded into (−π/2, π/2].
        /// </summary>
        public static double RotationFor(TargetFrame target, ScopeBoxTemplate template)
        {
            if (target == null || template == null) return 0.0;

            double extra = ShouldSwapAxes(template) ? HalfPi : 0.0;
            return Normalize(target.AngleRadians - template.AngleRadians - extra);
        }
    }
}
