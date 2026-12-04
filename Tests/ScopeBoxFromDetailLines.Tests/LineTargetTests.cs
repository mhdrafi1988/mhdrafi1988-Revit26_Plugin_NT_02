using Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Geometry;
using Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Models;
using Xunit;

namespace ScopeBoxFromDetailLines.Tests
{
    public class LineTargetTests
    {
        [Fact]
        public void A_line_gives_its_midpoint_its_direction_and_no_width()
        {
            TargetFrame frame = LineTarget.FromLine(TestShapes.Seg(7, 0, 0, 10, 0));

            Assert.Equal(5.0, frame.Centre.X, 9);
            Assert.Equal(0.0, frame.Centre.Y, 9);
            Assert.Equal(0.0, frame.AngleRadians, 9);
            Assert.Equal(10.0, frame.ExtentAlong, 9);
            Assert.Equal(0.0, frame.ExtentAcross, 9);
        }

        [Fact]
        public void A_sloping_line_keeps_its_angle()
        {
            TargetFrame frame = LineTarget.FromLine(TestShapes.Seg(7, 0, 0, 10, 10));

            Assert.Equal(TestShapes.Deg(45), frame.AngleRadians, 9);
            Assert.Equal(System.Math.Sqrt(200), frame.ExtentAlong, 9);
        }

        [Fact]
        public void A_zero_length_line_has_no_extent()
        {
            TargetFrame frame = LineTarget.FromLine(TestShapes.Seg(7, 4, 4, 4, 4));

            Assert.Equal(0.0, frame.ExtentAlong, 9);
            Assert.Equal(4.0, frame.Centre.X, 9);
        }

        [Fact]
        public void A_null_line_gives_no_frame() => Assert.Null(LineTarget.FromLine(null));
    }
}
