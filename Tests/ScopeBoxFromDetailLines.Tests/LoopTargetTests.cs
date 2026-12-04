using System.Collections.Generic;
using Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Geometry;
using Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Models;
using Xunit;

namespace ScopeBoxFromDetailLines.Tests
{
    public class LoopTargetTests
    {
        [Fact]
        public void An_axis_aligned_rectangle_gives_its_own_size_and_centre()
        {
            TargetFrame frame = LoopTarget.FromOrderedLoop(TestShapes.Rectangle(40, 25));

            Assert.Equal(0.0, frame.AngleRadians, 9);
            Assert.Equal(40.0, frame.ExtentAlong, 9);
            Assert.Equal(25.0, frame.ExtentAcross, 9);
            Assert.Equal(20.0, frame.Centre.X, 9);
            Assert.Equal(12.5, frame.Centre.Y, 9);
        }

        [Fact]
        public void A_rotated_rectangle_keeps_its_true_size_and_comes_back_rotated()
        {
            double angle = TestShapes.Deg(30);
            TargetFrame frame = LoopTarget.FromOrderedLoop(TestShapes.RotatedRectangle(40, 25, angle));

            Assert.Equal(angle, frame.AngleRadians, 9);
            Assert.Equal(40.0, frame.ExtentAlong, 9);
            Assert.Equal(25.0, frame.ExtentAcross, 9);

            Pt2 expectedCentre = new Pt2(20, 12.5).Rotate(angle);
            Assert.Equal(expectedCentre.X, frame.Centre.X, 9);
            Assert.Equal(expectedCentre.Y, frame.Centre.Y, 9);
        }

        [Fact]
        public void ExtentAlong_is_always_the_longer_side()
        {
            // Tall rectangle: the longest edge runs along Y, so the frame turns 90°.
            TargetFrame frame = LoopTarget.FromOrderedLoop(TestShapes.Rectangle(25, 40));

            Assert.Equal(40.0, frame.ExtentAlong, 9);
            Assert.Equal(25.0, frame.ExtentAcross, 9);
            Assert.True(frame.ExtentAlong >= frame.ExtentAcross);
        }

        [Fact]
        public void An_L_shaped_loop_is_covered_by_the_box()
        {
            var lShape = new List<CurveSegment>
            {
                TestShapes.Seg(1, 0, 0, 30, 0),
                TestShapes.Seg(2, 30, 0, 30, 10),
                TestShapes.Seg(3, 30, 10, 12, 10),
                TestShapes.Seg(4, 12, 10, 12, 20),
                TestShapes.Seg(5, 12, 20, 0, 20),
                TestShapes.Seg(6, 0, 20, 0, 0)
            };

            TargetFrame frame = LoopTarget.FromOrderedLoop(lShape);

            Assert.Equal(30.0, frame.ExtentAlong, 9);
            Assert.Equal(20.0, frame.ExtentAcross, 9);
            Assert.Equal(15.0, frame.Centre.X, 9);
            Assert.Equal(10.0, frame.Centre.Y, 9);
        }

        [Fact]
        public void An_empty_loop_gives_no_frame()
        {
            Assert.Null(LoopTarget.FromOrderedLoop(null));
            Assert.Null(LoopTarget.FromOrderedLoop(new List<CurveSegment>()));
        }
    }
}
