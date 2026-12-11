using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;

namespace Revit26_Plugin_Revised.RoofEdgeAroundSections.V007
{
    /// <summary>
    /// Detects 2D (plan-view XY) bounding-box overlaps between planned sections
    /// and groups transitively overlapping sections via union-find.
    /// </summary>
    public static class IntersectionDetectionService
    {
        /// <summary>
        /// Finds groups of planned sections whose 2D footprints overlap.
        /// Returns only groups with 2+ members (single non-overlapping sections are excluded).
        /// </summary>
        public static List<IntersectionGroup> FindGroups(
            IList<PlannedSection> rows,
            RoofEdgeSectionsSettings settings)
        {
            var readyRows = rows
                .Where(r => r.IsIncluded && r.Status == PlannedSectionStatus.Ready)
                .ToList();

            if (readyRows.Count < 2)
                return new List<IntersectionGroup>();

            var footprints = readyRows
                .Select(r => new { Row = r, Corners = ComputeFootprintCorners(r, settings) })
                .ToList();

            int n = footprints.Count;
            int[] parent = new int[n];
            for (int i = 0; i < n; i++) parent[i] = i;

            for (int i = 0; i < n; i++)
            {
                for (int j = i + 1; j < n; j++)
                {
                    if (ObbOverlap2D(footprints[i].Corners, footprints[j].Corners))
                    {
                        Union(parent, i, j);
                    }
                }
            }

            var groups = new Dictionary<int, IntersectionGroup>();
            for (int i = 0; i < n; i++)
            {
                int root = Find(parent, i);
                if (!groups.ContainsKey(root))
                    groups[root] = new IntersectionGroup();
                groups[root].Members.Add(footprints[i].Row);
            }

            int idx = 1;
            var result = new List<IntersectionGroup>();
            foreach (var g in groups.Values.Where(g => g.Members.Count >= 2))
            {
                g.GroupIndex = idx++;
                result.Add(g);
            }

            return result;
        }

        /// <summary>
        /// Computes the 4 XY corners of a planned section's footprint using the same
        /// geometry as SectionCreationService.BuildSectionBoundingBox.
        /// </summary>
        private static XYZ[] ComputeFootprintCorners(PlannedSection row, RoofEdgeSectionsSettings settings)
        {
            double marginOutwardFeet = UnitUtils.ConvertToInternalUnits(settings.MarginOutwardMm, UnitTypeId.Millimeters);
            double lengthInsideRoofFeet = UnitUtils.ConvertToInternalUnits(settings.LengthInsideRoofMm, UnitTypeId.Millimeters);
            double halfFarLength = UnitUtils.ConvertToInternalUnits(settings.SectionFarLengthMm, UnitTypeId.Millimeters) / 2.0;

            XYZ upDir = XYZ.BasisZ;
            XYZ tangent = row.InwardNormal.CrossProduct(upDir).Normalize();
            XYZ viewDir = tangent;
            XYZ rightDir = row.InwardNormal;

            bool isLookingDown = viewDir.Y < -1e-9;
            bool isPureLeft = Math.Abs(viewDir.Y) < 1e-9 && viewDir.X < -1e-9;
            if (isLookingDown || isPureLeft)
            {
                rightDir = rightDir.Negate();
                viewDir = viewDir.Negate();
            }

            XYZ origin = row.EdgeMidpoint;

            XYZ c1 = origin + rightDir * (-marginOutwardFeet) + viewDir * (-halfFarLength);
            XYZ c2 = origin + rightDir * (lengthInsideRoofFeet) + viewDir * (-halfFarLength);
            XYZ c3 = origin + rightDir * (lengthInsideRoofFeet) + viewDir * (halfFarLength);
            XYZ c4 = origin + rightDir * (-marginOutwardFeet) + viewDir * (halfFarLength);

            return new[]
            {
                new XYZ(c1.X, c1.Y, 0),
                new XYZ(c2.X, c2.Y, 0),
                new XYZ(c3.X, c3.Y, 0),
                new XYZ(c4.X, c4.Y, 0)
            };
        }

        /// <summary>
        /// Separating Axis Theorem for two convex quadrilaterals in 2D (XY plane).
        /// Returns true if the two oriented rectangles overlap.
        /// </summary>
        private static bool ObbOverlap2D(XYZ[] a, XYZ[] b)
        {
            XYZ[] axes = GetSeparatingAxes(a).Concat(GetSeparatingAxes(b)).ToArray();

            foreach (XYZ axis in axes)
            {
                ProjectOntoAxis(a, axis, out double aMin, out double aMax);
                ProjectOntoAxis(b, axis, out double bMin, out double bMax);

                if (aMax < bMin || bMax < aMin)
                    return false;
            }

            return true;
        }

        private static XYZ[] GetSeparatingAxes(XYZ[] corners)
        {
            var axes = new XYZ[2];
            XYZ edge0 = corners[1] - corners[0];
            XYZ edge1 = corners[3] - corners[0];
            axes[0] = new XYZ(-edge0.Y, edge0.X, 0).Normalize();
            axes[1] = new XYZ(-edge1.Y, edge1.X, 0).Normalize();
            return axes;
        }

        private static void ProjectOntoAxis(XYZ[] corners, XYZ axis, out double min, out double max)
        {
            min = double.MaxValue;
            max = double.MinValue;
            foreach (XYZ c in corners)
            {
                double proj = c.X * axis.X + c.Y * axis.Y;
                if (proj < min) min = proj;
                if (proj > max) max = proj;
            }
        }

        private static int Find(int[] parent, int i)
        {
            while (parent[i] != i)
            {
                parent[i] = parent[parent[i]];
                i = parent[i];
            }
            return i;
        }

        private static void Union(int[] parent, int a, int b)
        {
            int ra = Find(parent, a);
            int rb = Find(parent, b);
            if (ra != rb) parent[rb] = ra;
        }
    }
}
