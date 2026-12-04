using System.Collections.Generic;
using Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Models;
using Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Services;
using Xunit;

namespace ScopeBoxFromDetailLines.Tests
{
    public class LoopAssemblerTests
    {
        private const double Tol = 0.02;   // about 6 mm

        [Fact]
        public void A_closed_rectangle_orders_into_one_chain()
        {
            bool ok = LoopAssembler.TryOrderClosed(TestShapes.Rectangle(40, 25), Tol,
                out List<CurveSegment> ordered, out string error);

            Assert.True(ok, error);
            Assert.Equal(4, ordered.Count);
            Assert.Equal(string.Empty, error);

            // Each segment's end meets the next one's start.
            for (int i = 0; i < ordered.Count; i++)
            {
                Pt2 next = ordered[(i + 1) % ordered.Count].Start;
                Assert.True(ordered[i].End.IsAlmost(next, Tol));
            }
        }

        [Fact]
        public void Segments_given_in_a_jumbled_order_and_direction_still_chain()
        {
            var jumbled = new List<CurveSegment>
            {
                TestShapes.Seg(3, 40, 25, 0, 25),
                TestShapes.Seg(1, 0, 0, 40, 0),
                TestShapes.Seg(4, 0, 0, 0, 25),    // drawn the other way round
                TestShapes.Seg(2, 40, 0, 40, 25)
            };

            Assert.True(LoopAssembler.TryOrderClosed(jumbled, Tol, out List<CurveSegment> ordered, out string error),
                error);
            Assert.Equal(4, ordered.Count);
        }

        [Fact]
        public void A_gap_inside_the_tolerance_still_closes()
        {
            List<CurveSegment> almost = TestShapes.Rectangle(40, 25);
            almost[3] = TestShapes.Seg(4, 0, 25, 0, 0.01);   // 0.01 ft ≈ 3 mm short

            Assert.True(LoopAssembler.TryOrderClosed(almost, Tol, out _, out string error), error);
        }

        [Fact]
        public void A_gap_beyond_the_tolerance_is_reported_not_bridged()
        {
            List<CurveSegment> open = TestShapes.Rectangle(40, 25);
            open[3] = TestShapes.Seg(4, 0, 25, 0, 5);        // 5 ft short

            Assert.False(LoopAssembler.TryOrderClosed(open, Tol, out _, out string error));
            Assert.Contains("open by", error);
        }

        [Fact]
        public void Lines_that_do_not_touch_are_reported()
        {
            var apart = new List<CurveSegment>
            {
                TestShapes.Seg(1, 0, 0, 10, 0),
                TestShapes.Seg(2, 10, 0, 10, 10),
                TestShapes.Seg(3, 500, 500, 510, 500)
            };

            Assert.False(LoopAssembler.TryOrderClosed(apart, Tol, out _, out string error));
            Assert.Contains("do not form one chain", error);
        }

        [Fact]
        public void Fewer_than_three_lines_cannot_be_a_loop()
        {
            var two = new List<CurveSegment>
            {
                TestShapes.Seg(1, 0, 0, 10, 0),
                TestShapes.Seg(2, 10, 0, 0, 0)
            };

            Assert.False(LoopAssembler.TryOrderClosed(two, Tol, out _, out string error));
            Assert.Contains("at least three", error);
            Assert.False(LoopAssembler.TryOrderClosed(null, Tol, out _, out _));
        }
    }
}
