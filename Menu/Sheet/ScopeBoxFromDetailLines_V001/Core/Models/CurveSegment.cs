using System;

namespace Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Models
{
    /// <summary>
    /// One picked detail line, reduced to the plan geometry this tool needs: its element id and its
    /// two endpoints in internal feet. Revit-free on purpose — the Revit side builds these in
    /// Infrastructure/Revit/CurveCollector.
    /// </summary>
    public sealed class CurveSegment
    {
        /// <summary>Id of the source detail line, as a plain number (<c>ElementId.Value</c>).</summary>
        public long ElementId { get; }

        /// <summary>Start point on the plan plane, in internal feet.</summary>
        public Pt2 Start { get; }

        /// <summary>End point on the plan plane, in internal feet.</summary>
        public Pt2 End { get; }

        /// <summary>Elevation the source curve sits at, in internal feet; used only when building a crop loop.</summary>
        public double Elevation { get; }

        /// <summary>Creates a segment from its element id, endpoints and elevation (all in internal feet).</summary>
        public CurveSegment(long elementId, Pt2 start, Pt2 end, double elevation = 0)
        {
            ElementId = elementId;
            Start = start;
            End = end;
            Elevation = elevation;
        }

        /// <summary>Length, in internal feet.</summary>
        public double Length => (End - Start).Length;

        /// <summary>Midpoint.</summary>
        public Pt2 Midpoint => Start.MidpointTo(End);

        /// <summary>Unit direction from <see cref="Start"/> to <see cref="End"/>.</summary>
        public Pt2 Direction => (End - Start).Normalized();

        /// <summary>Direction angle from model +X, in radians, in (−π, π].</summary>
        public double AngleRadians
        {
            get
            {
                Pt2 d = End - Start;
                return Math.Atan2(d.Y, d.X);
            }
        }

        /// <summary>This segment with its endpoints swapped.</summary>
        public CurveSegment Reversed() => new CurveSegment(ElementId, End, Start, Elevation);
    }
}
