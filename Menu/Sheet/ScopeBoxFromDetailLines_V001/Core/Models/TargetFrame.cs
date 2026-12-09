namespace Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Models
{
    /// <summary>
    /// Where and how a scope box should sit: a centre on the plan plane, a rotation, and the extent
    /// the user set out. <see cref="ExtentAlong"/> runs along <see cref="AngleRadians"/>;
    /// <see cref="ExtentAcross"/> is perpendicular to it. A single picked line has no width, so its
    /// <see cref="ExtentAcross"/> is zero.
    /// </summary>
    public sealed class TargetFrame
    {
        /// <summary>Centre of the area, in internal feet.</summary>
        public Pt2 Centre { get; }

        /// <summary>Rotation of the area's long axis from model +X, in radians.</summary>
        public double AngleRadians { get; }

        /// <summary>Extent along <see cref="AngleRadians"/>, in internal feet.</summary>
        public double ExtentAlong { get; }

        /// <summary>Extent perpendicular to <see cref="AngleRadians"/>, in internal feet; zero for a single line.</summary>
        public double ExtentAcross { get; }

        /// <summary>Creates a target frame. Extents are in internal feet, the angle in radians.</summary>
        public TargetFrame(Pt2 centre, double angleRadians, double extentAlong, double extentAcross)
        {
            Centre = centre;
            AngleRadians = angleRadians;
            ExtentAlong = extentAlong;
            ExtentAcross = extentAcross;
        }
    }
}
