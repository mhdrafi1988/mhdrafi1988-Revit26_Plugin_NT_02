using Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Models;

namespace Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Geometry
{
    /// <summary>Turns one picked detail line into a placement target.</summary>
    public static class LineTarget
    {
        /// <summary>
        /// The target for <paramref name="segment"/>: centred on its midpoint, long axis along the
        /// line, no width (a line sets out a position and a direction, not an area).
        /// </summary>
        public static TargetFrame FromLine(CurveSegment segment)
        {
            if (segment == null) return null;
            return new TargetFrame(segment.Midpoint, segment.AngleRadians, segment.Length, 0.0);
        }
    }
}
