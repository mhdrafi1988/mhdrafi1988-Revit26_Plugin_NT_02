using System;
using System.Collections.Generic;
using Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Models;

namespace ScopeBoxFromDetailLines.Tests
{
    /// <summary>Shared geometry for the tests. All values are in internal feet.</summary>
    internal static class TestShapes
    {
        internal static CurveSegment Seg(long id, double x0, double y0, double x1, double y1) =>
            new CurveSegment(id, new Pt2(x0, y0), new Pt2(x1, y1));

        /// <summary>A closed rectangle, width × height, with its lower-left corner at the origin.</summary>
        internal static List<CurveSegment> Rectangle(double width, double height) => new List<CurveSegment>
        {
            Seg(1, 0, 0, width, 0),
            Seg(2, width, 0, width, height),
            Seg(3, width, height, 0, height),
            Seg(4, 0, height, 0, 0)
        };

        /// <summary>The same rectangle, every point rotated about the origin by <paramref name="radians"/>.</summary>
        internal static List<CurveSegment> RotatedRectangle(double width, double height, double radians)
        {
            var rotated = new List<CurveSegment>();
            foreach (CurveSegment s in Rectangle(width, height))
                rotated.Add(new CurveSegment(s.ElementId, s.Start.Rotate(radians), s.End.Rotate(radians)));

            return rotated;
        }

        /// <summary>A template scope box centred at the origin, unrotated.</summary>
        internal static ScopeBoxTemplate Template(string name, double sizeX, double sizeY,
            double angle = 0.0, double sizeZ = 30.0) =>
            new ScopeBoxTemplate(100, name, Pt2.Zero, angle, sizeX, sizeY, sizeZ);

        internal const double Tol = 1e-9;
        internal static double Deg(double degrees) => degrees * Math.PI / 180.0;
    }
}
