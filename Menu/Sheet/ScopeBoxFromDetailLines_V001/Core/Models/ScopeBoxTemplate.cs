using System;

namespace Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Models
{
    /// <summary>
    /// A scope box already in the model, read as a template to copy. The Revit API cannot create a
    /// scope box or set its X/Y extents, so every box this tool places is a copy of one of these and
    /// carries its size.
    /// </summary>
    public sealed class ScopeBoxTemplate
    {
        /// <summary>Id of the scope box, as a plain number (<c>ElementId.Value</c>).</summary>
        public long ElementId { get; }

        /// <summary>The scope box's name as it appears in Revit.</summary>
        public string Name { get; }

        /// <summary>Centre of the box on the plan plane, in internal feet.</summary>
        public Pt2 Centre { get; }

        /// <summary>Rotation of the box's own X axis from model +X, in radians.</summary>
        public double AngleRadians { get; }

        /// <summary>Size along the box's own X axis, in internal feet.</summary>
        public double SizeX { get; }

        /// <summary>Size along the box's own Y axis, in internal feet.</summary>
        public double SizeY { get; }

        /// <summary>Vertical size, in internal feet.</summary>
        public double SizeZ { get; }

        /// <summary>Creates a template description. Sizes and the centre are in internal feet.</summary>
        public ScopeBoxTemplate(long elementId, string name, Pt2 centre, double angleRadians,
            double sizeX, double sizeY, double sizeZ)
        {
            ElementId = elementId;
            Name = name;
            Centre = centre;
            AngleRadians = angleRadians;
            SizeX = sizeX;
            SizeY = sizeY;
            SizeZ = sizeZ;
        }

        /// <summary>The longer of the two plan sides, in internal feet.</summary>
        public double LongSide => Math.Max(SizeX, SizeY);

        /// <summary>The shorter of the two plan sides, in internal feet.</summary>
        public double ShortSide => Math.Min(SizeX, SizeY);

        /// <summary>Plan area, in square feet; used to rank candidate templates.</summary>
        public double PlanArea => SizeX * SizeY;

        /// <summary>"Name — 40000 × 25000 mm", for the template dropdown.</summary>
        public string Display =>
            $"{Name} — {Units.ToMm(SizeX):F0} × {Units.ToMm(SizeY):F0} mm";
    }
}
