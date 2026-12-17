// =======================================================
// File: PlanPolygonTests.cs
// Unit tests for PlanPolygon (Auto Slope By Point 34.2.0): the plan outline that answers the
// path checks without calling the Revit API. Covers containment, openings treated as off the
// roof, and the conservative margin that decides when the Revit face test still has the say.
// =======================================================

using System.Collections.Generic;
using Revit26_Plugin_Revised.AutoSlopeByPoint.V034.Core.Models;
using Revit26_Plugin_Revised.AutoSlopeByPoint.V034.Core.Services;
using Xunit;

namespace AutoSlopeByPointV034.Tests
{
    public class PlanPolygonTests
    {
        /// <summary>A 100 x 100 ft square, counter-clockwise.</summary>
        private static List<Point3> Square(double x0, double y0, double size) => new List<Point3>
        {
            new Point3(x0, y0, 0),
            new Point3(x0 + size, y0, 0),
            new Point3(x0 + size, y0 + size, 0),
            new Point3(x0, y0 + size, 0),
        };

        private static PlanPolygon OneSquare() =>
            new PlanPolygon(new List<IReadOnlyList<Point3>> { Square(0, 0, 100) });

        /// <summary>A 100 ft square with a 20 ft opening in the middle.</summary>
        private static PlanPolygon SquareWithOpening() =>
            new PlanPolygon(new List<IReadOnlyList<Point3>> { Square(0, 0, 100), Square(40, 40, 20) });

        [Fact]
        public void EmptyInput_IsNotUsable()
        {
            var polygon = new PlanPolygon(null);
            Assert.False(polygon.IsUsable);
            Assert.Equal(0, polygon.SegmentCount);
            // An unusable outline must never claim a point is off the roof: the caller falls back to Revit.
            Assert.False(polygon.Contains(10, 10));
            Assert.False(polygon.IsOutsideByMoreThan(1000, 1000, 1));
        }

        [Fact]
        public void Square_ContainsInsideAndRejectsOutside()
        {
            PlanPolygon polygon = OneSquare();
            Assert.True(polygon.IsUsable);

            Assert.True(polygon.Contains(50, 50));
            Assert.True(polygon.Contains(0.5, 0.5));
            Assert.True(polygon.Contains(99.5, 99.5));

            Assert.False(polygon.Contains(-1, 50));
            Assert.False(polygon.Contains(101, 50));
            Assert.False(polygon.Contains(50, -1));
            Assert.False(polygon.Contains(50, 101));
        }

        [Fact]
        public void Opening_CountsAsOffTheRoof()
        {
            PlanPolygon polygon = SquareWithOpening();

            Assert.True(polygon.Contains(10, 10));   // on the roof
            Assert.False(polygon.Contains(50, 50));  // inside the opening
            Assert.True(polygon.Contains(39, 50));   // just outside the opening
        }

        [Fact]
        public void Margin_KeepsTheFaceTestInChargeNearEveryEdge()
        {
            PlanPolygon polygon = SquareWithOpening();
            const double margin = 0.5;

            // Well away from the roof: a safe reject.
            Assert.True(polygon.IsOutsideByMoreThan(-10, 50, margin));
            Assert.True(polygon.IsOutsideByMoreThan(50, 50, margin)); // deep inside the opening

            // Within the margin of an edge: not a safe reject, whichever side of the edge.
            Assert.False(polygon.IsOutsideByMoreThan(-0.25, 50, margin));  // just outside the outer edge
            Assert.False(polygon.IsOutsideByMoreThan(40.25, 50, margin));  // just inside the opening edge

            // On the roof is never a reject.
            Assert.False(polygon.IsOutsideByMoreThan(10, 10, margin));
        }

        [Fact]
        public void Margin_OfZero_StillRejectsOnlyPointsOffTheRoof()
        {
            PlanPolygon polygon = OneSquare();

            Assert.True(polygon.IsOutsideByMoreThan(-5, 50, 0));
            Assert.False(polygon.IsOutsideByMoreThan(50, 50, 0));
        }

        [Fact]
        public void LShape_RejectsThePointInTheNotch()
        {
            // 100 x 100 with the top-right quarter cut away.
            var ring = new List<Point3>
            {
                new Point3(0, 0, 0),
                new Point3(100, 0, 0),
                new Point3(100, 50, 0),
                new Point3(50, 50, 0),
                new Point3(50, 100, 0),
                new Point3(0, 100, 0),
            };
            var polygon = new PlanPolygon(new List<IReadOnlyList<Point3>> { ring });

            Assert.True(polygon.Contains(25, 25));
            Assert.True(polygon.Contains(75, 25));
            Assert.True(polygon.Contains(25, 75));
            Assert.False(polygon.Contains(75, 75));              // the notch
            Assert.True(polygon.IsOutsideByMoreThan(75, 75, 1)); // and it is a safe reject
        }
    }
}
