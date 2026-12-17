// =======================================================
// File: PlanOutlineTests.cs
// Unit tests for Shared/Services/PlanOutline.cs: the plan outline that answers the slope tools'
// path checks without calling the Revit API. Covers containment, openings treated as off the
// roof, and the conservative margin that decides when the Revit face test still has the say.
// =======================================================

using System.Collections.Generic;
using Revit26_Plugin_Revised.Shared.Services;
using Xunit;

namespace PlanOutline.Tests
{
    public class PlanOutlineTests
    {
        /// <summary>A 100 x 100 ft square, counter-clockwise.</summary>
        private static List<(double X, double Y)> Square(double x0, double y0, double size) =>
            new List<(double X, double Y)>
            {
                (x0, y0),
                (x0 + size, y0),
                (x0 + size, y0 + size),
                (x0, y0 + size),
            };

        private static Revit26_Plugin_Revised.Shared.Services.PlanOutline OneSquare() =>
            new Revit26_Plugin_Revised.Shared.Services.PlanOutline(
                new List<IReadOnlyList<(double X, double Y)>> { Square(0, 0, 100) });

        /// <summary>A 100 ft square with a 20 ft opening in the middle.</summary>
        private static Revit26_Plugin_Revised.Shared.Services.PlanOutline SquareWithOpening() =>
            new Revit26_Plugin_Revised.Shared.Services.PlanOutline(
                new List<IReadOnlyList<(double X, double Y)>> { Square(0, 0, 100), Square(40, 40, 20) });

        [Fact]
        public void EmptyInput_IsNotUsable()
        {
            var polygon = new Revit26_Plugin_Revised.Shared.Services.PlanOutline(null);
            Assert.False(polygon.IsUsable);
            Assert.Equal(0, polygon.SegmentCount);
            // An unusable outline must never claim a point is off the roof: the caller falls back to Revit.
            Assert.False(polygon.Contains(10, 10));
            Assert.False(polygon.IsOutsideByMoreThan(1000, 1000, 1));
        }

        [Fact]
        public void Square_ContainsInsideAndRejectsOutside()
        {
            var polygon = OneSquare();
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
            var polygon = SquareWithOpening();

            Assert.True(polygon.Contains(10, 10));   // on the roof
            Assert.False(polygon.Contains(50, 50));  // inside the opening
            Assert.True(polygon.Contains(39, 50));   // just outside the opening
        }

        [Fact]
        public void Margin_KeepsTheFaceTestInChargeNearEveryEdge()
        {
            var polygon = SquareWithOpening();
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
            var polygon = OneSquare();

            Assert.True(polygon.IsOutsideByMoreThan(-5, 50, 0));
            Assert.False(polygon.IsOutsideByMoreThan(50, 50, 0));
        }

        [Fact]
        public void LShape_RejectsThePointInTheNotch()
        {
            // 100 x 100 with the top-right quarter cut away.
            var ring = new List<(double X, double Y)>
            {
                (0, 0), (100, 0), (100, 50), (50, 50), (50, 100), (0, 100),
            };
            var polygon = new Revit26_Plugin_Revised.Shared.Services.PlanOutline(
                new List<IReadOnlyList<(double X, double Y)>> { ring });

            Assert.True(polygon.Contains(25, 25));
            Assert.True(polygon.Contains(75, 25));
            Assert.True(polygon.Contains(25, 75));
            Assert.False(polygon.Contains(75, 75));              // the notch
            Assert.True(polygon.IsOutsideByMoreThan(75, 75, 1)); // and it is a safe reject
        }
    }
}
