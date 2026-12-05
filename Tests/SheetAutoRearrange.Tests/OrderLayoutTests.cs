using Revit26_Plugin_Revised.SheetAutoRearrange.V031.Core.Models;
using Revit26_Plugin_Revised.SheetAutoRearrange.V031.Core.Services;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace SheetAutoRearrange.Tests
{
    /// <summary>Order layout helpers (V031): in-order rows, strips, corners, drag moves, reading order, presets.</summary>
    public class OrderLayoutTests
    {
        private const double Eps = 1e-9;

        [Fact]
        public void PackInOrder_KeepsOrderAndWraps()
        {
            var sizes = new List<(double, double)> { (100, 50), (100, 80), (100, 40), (250, 30) };
            var slots = OrderLayout.PackInOrder(sizes, containerWidth: 330, hGap: 10, vGap: 20, RowAlignment.Top, out double total);

            // Row 1: boxes 0, 1, 2 left to right (100 + 10 + 100 + 10 + 100 = 320 <= 330).
            Assert.Equal(0, slots[0].X, 6);
            Assert.Equal(110, slots[1].X, 6);
            Assert.Equal(220, slots[2].X, 6);
            Assert.All(slots.Take(3), s => Assert.Equal(0, s.Y, 6));
            // Row 2 starts below the tallest of row 1 (80) plus the gap.
            Assert.Equal(0, slots[3].X, 6);
            Assert.Equal(100, slots[3].Y, 6);
            Assert.Equal(130, total, 6);
            Assert.Equal(new[] { 0, 1, 2, 3 }, slots.Select(s => s.Index));
        }

        [Theory]
        [InlineData(RowAlignment.Top, 0)]
        [InlineData(RowAlignment.Center, 15)]
        [InlineData(RowAlignment.Bottom, 30)]
        public void PackInOrder_AlignsWithinRow(RowAlignment align, double expectedTopOfShortBox)
        {
            var sizes = new List<(double, double)> { (50, 60), (50, 30) };
            var slots = OrderLayout.PackInOrder(sizes, 200, 5, 5, align, out _);
            Assert.Equal(expectedTopOfShortBox, slots[1].Y, 6);
        }

        [Fact]
        public void PackInOrder_TooWideBoxGetsOwnRow()
        {
            var sizes = new List<(double, double)> { (50, 10), (500, 10), (50, 10) };
            var slots = OrderLayout.PackInOrder(sizes, 200, 5, 5, RowAlignment.Top, out double total);
            Assert.Equal(0, slots[0].Y, 6);
            Assert.Equal(15, slots[1].Y, 6);
            Assert.Equal(30, slots[2].Y, 6);
            Assert.Equal(40, total, 6);
        }

        [Fact]
        public void PackInOrder_Empty()
        {
            var slots = OrderLayout.PackInOrder(new List<(double, double)>(), 100, 5, 5, RowAlignment.Top, out double total);
            Assert.Empty(slots);
            Assert.Equal(0, total, 6);
        }

        [Fact]
        public void ReserveStrip_RightAndLeft()
        {
            var area = new OrderLayout.Box(0, 0, 600, 400);

            var (strip, rest) = OrderLayout.ReserveStrip(area, 120, right: true, hGap: 10);
            Assert.Equal(480, strip.MinX, 6);
            Assert.Equal(600, strip.MaxX, 6);
            Assert.Equal(400, strip.Height, 6);
            Assert.Equal(0, rest.MinX, 6);
            Assert.Equal(470, rest.MaxX, 6);

            (strip, rest) = OrderLayout.ReserveStrip(area, 120, right: false, hGap: 10);
            Assert.Equal(0, strip.MinX, 6);
            Assert.Equal(120, strip.MaxX, 6);
            Assert.Equal(130, rest.MinX, 6);
            Assert.Equal(600, rest.MaxX, 6);
        }

        [Fact]
        public void ReserveStrip_NeverWiderThanArea()
        {
            var area = new OrderLayout.Box(0, 0, 100, 100);
            var (strip, rest) = OrderLayout.ReserveStrip(area, 500, right: true, hGap: 10);
            Assert.Equal(100, strip.Width, 6);
            Assert.Equal(0, rest.Width, 6);
        }

        [Fact]
        public void ReserveCorner_BottomRight_KeepsLargerRest()
        {
            var area = new OrderLayout.Box(0, 0, 600, 400);

            // Short, wide block: the band above it (600 x 330) beats the column beside it (390 x 400).
            var (block, rest) = OrderLayout.ReserveCorner(area, 200, 60, GroupPlacementRule.BottomRight, 10, 10);
            Assert.Equal(400, block.MinX, 6);
            Assert.Equal(600, block.MaxX, 6);
            Assert.Equal(0, block.MinY, 6);
            Assert.Equal(60, block.MaxY, 6);
            Assert.Equal(70, rest.MinY, 6);
            Assert.Equal(600, rest.Width, 6);

            // Tall, narrow block: the column beside it wins.
            (block, rest) = OrderLayout.ReserveCorner(area, 80, 300, GroupPlacementRule.BottomRight, 10, 10);
            Assert.Equal(0, rest.MinX, 6);
            Assert.Equal(510, rest.MaxX, 6);
            Assert.Equal(400, rest.Height, 6);
        }

        [Fact]
        public void ReserveCorner_TopLeft()
        {
            var area = new OrderLayout.Box(0, 0, 600, 400);
            var (block, rest) = OrderLayout.ReserveCorner(area, 150, 50, GroupPlacementRule.TopLeft, 10, 10);
            Assert.Equal(0, block.MinX, 6);
            Assert.Equal(400, block.MaxY, 6);
            Assert.Equal(350, block.MinY, 6);
            Assert.Equal(340, rest.MaxY, 6);
            Assert.Equal(0, rest.MinY, 6);
        }

        [Fact]
        public void ReserveCorner_RejectsNonCorner()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() =>
                OrderLayout.ReserveCorner(new OrderLayout.Box(0, 0, 1, 1), 1, 1, GroupPlacementRule.NewRow, 0, 0));
        }

        [Fact]
        public void MoveTo_DownLandsAfterTarget_UpLandsBefore()
        {
            var list = new List<string> { "A", "B", "C", "D" };
            Assert.True(OrderLayout.MoveTo(list, "A", "C"));
            Assert.Equal(new[] { "B", "C", "A", "D" }, list);

            Assert.True(OrderLayout.MoveTo(list, "D", "B"));
            Assert.Equal(new[] { "D", "B", "C", "A" }, list);

            Assert.False(OrderLayout.MoveTo(list, "B", "B"));
            Assert.False(OrderLayout.MoveTo(list, "X", "B"));
            Assert.Equal(new[] { "D", "B", "C", "A" }, list);
        }

        [Fact]
        public void ReadingOrder_TopRowFirstLeftToRight()
        {
            var centres = new List<(double, double)>
            {
                (300, 100), // bottom row, right
                (100, 300), // top row, left
                (50, 98),   // bottom row, left (within tolerance of 100)
                (250, 305)  // top row, right
            };
            Assert.Equal(new[] { 1, 3, 2, 0 }, OrderLayout.ReadingOrder(centres, rowTolerance: 10));
        }

        [Fact]
        public void ApplySavedOrder_ListedFirstRestKeepPlace()
        {
            var names = new List<string> { "A", "B", "C", "D" };
            var order = OrderLayout.ApplySavedOrder(names, new List<string> { "C", "X", "A" });
            Assert.Equal(new[] { 2, 0, 1, 3 }, order);
        }

        [Fact]
        public void RuleKinds()
        {
            Assert.True(GroupPlacementRule.LeftStrip.IsStrip());
            Assert.True(GroupPlacementRule.BottomRight.IsCorner());
            Assert.False(GroupPlacementRule.Continue.IsReserved());
            Assert.False(GroupPlacementRule.NewRow.IsReserved());
        }
    }
}
