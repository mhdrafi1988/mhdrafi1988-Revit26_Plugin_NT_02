using System;
using System.Collections.Generic;
using System.Linq;
using Revit26_Plugin_Revised.SheetAutoRearrange.V032.Core.Models;

namespace Revit26_Plugin_Revised.SheetAutoRearrange.V032.Core.Services
{
    /// <summary>
    /// V031 NEW. Revit-free layout helpers for the ordering features, kept free of Revit types so the unit tests
    /// in <c>Tests/SheetAutoRearrange.Tests</c> can run them. Units are whatever the caller uses (feet in the tool).
    /// </summary>
    public static class OrderLayout
    {
        /// <summary>One box placed by <see cref="PackInOrder"/>: index into the input list, and its top-left
        /// corner measured from the container's top-left (X to the right, Y downwards).</summary>
        public readonly struct OrderedSlot
        {
            /// <summary>Index of the box in the input list.</summary>
            public int Index { get; }

            /// <summary>Left edge, from the container's left edge.</summary>
            public double X { get; }

            /// <summary>Top edge, downwards from the container's top edge.</summary>
            public double Y { get; }

            /// <summary>Creates a slot.</summary>
            public OrderedSlot(int index, double x, double y)
            {
                Index = index;
                X = x;
                Y = y;
            }
        }

        /// <summary>
        /// Places boxes exactly in the given order: left to right, starting a new row when the next box would
        /// pass the container width. A row is as tall as its tallest box; boxes sit on the row's top, middle or
        /// bottom line (<paramref name="align"/>). A box wider than the container gets a row of its own. Every
        /// box is placed, even past the container's height; the caller flags those as not fitting.
        /// </summary>
        /// <param name="sizes">Width and height of each box, in placement order.</param>
        /// <param name="containerWidth">Width available.</param>
        /// <param name="hGap">Gap between boxes in a row.</param>
        /// <param name="vGap">Gap between rows.</param>
        /// <param name="align">Line the boxes of a row share.</param>
        /// <param name="totalHeight">Height of all the rows together.</param>
        /// <returns>One slot per box, in input order.</returns>
        public static List<OrderedSlot> PackInOrder(
            IReadOnlyList<(double W, double H)> sizes, double containerWidth, double hGap, double vGap,
            RowAlignment align, out double totalHeight)
        {
            if (sizes == null)
                throw new ArgumentNullException(nameof(sizes));

            var slots = new List<OrderedSlot>(sizes.Count);
            var rows = new List<List<int>>();
            var row = new List<int>();
            double rowWidth = 0;

            for (int i = 0; i < sizes.Count; i++)
            {
                double w = sizes[i].W;
                double advance = row.Count == 0 ? w : hGap + w;
                if (row.Count > 0 && rowWidth + advance > containerWidth + 1e-9)
                {
                    rows.Add(row);
                    row = new List<int>();
                    rowWidth = 0;
                    advance = w;
                }
                row.Add(i);
                rowWidth += advance;
            }
            if (row.Count > 0)
                rows.Add(row);

            var byIndex = new OrderedSlot[sizes.Count];
            double y = 0;
            for (int r = 0; r < rows.Count; r++)
            {
                double rowHeight = rows[r].Max(i => sizes[i].H);
                double x = 0;
                foreach (int i in rows[r])
                {
                    double h = sizes[i].H;
                    double top = align switch
                    {
                        RowAlignment.Top => y,
                        RowAlignment.Bottom => y + rowHeight - h,
                        _ => y + (rowHeight - h) / 2.0
                    };
                    byIndex[i] = new OrderedSlot(i, x, top);
                    x += sizes[i].W + hGap;
                }
                y += rowHeight + (r < rows.Count - 1 ? vGap : 0);
            }

            totalHeight = y;
            slots.AddRange(byIndex);
            return slots;
        }

        /// <summary>An axis-aligned rectangle, Y upwards (sheet convention).</summary>
        public readonly struct Box
        {
            /// <summary>Left edge.</summary>
            public double MinX { get; }

            /// <summary>Bottom edge.</summary>
            public double MinY { get; }

            /// <summary>Right edge.</summary>
            public double MaxX { get; }

            /// <summary>Top edge.</summary>
            public double MaxY { get; }

            /// <summary>Creates a rectangle from its edges.</summary>
            public Box(double minX, double minY, double maxX, double maxY)
            {
                MinX = minX;
                MinY = minY;
                MaxX = maxX;
                MaxY = maxY;
            }

            /// <summary>Width (0 when the edges cross).</summary>
            public double Width => Math.Max(0, MaxX - MinX);

            /// <summary>Height (0 when the edges cross).</summary>
            public double Height => Math.Max(0, MaxY - MinY);

            /// <summary>Area.</summary>
            public double Area => Width * Height;
        }

        /// <summary>
        /// Takes a full-height strip of <paramref name="stripWidth"/> off the left or right side of
        /// <paramref name="area"/>. Returns the strip and what is left for the other views (the strip width plus
        /// <paramref name="hGap"/> is removed). The strip is never wider than the area.
        /// </summary>
        public static (Box Strip, Box Remaining) ReserveStrip(Box area, double stripWidth, bool right, double hGap)
        {
            double w = Math.Min(Math.Max(0, stripWidth), area.Width);
            if (right)
            {
                var strip = new Box(area.MaxX - w, area.MinY, area.MaxX, area.MaxY);
                return (strip, new Box(area.MinX, area.MinY, Math.Max(area.MinX, strip.MinX - hGap), area.MaxY));
            }
            else
            {
                var strip = new Box(area.MinX, area.MinY, area.MinX + w, area.MaxY);
                return (strip, new Box(Math.Min(area.MaxX, strip.MaxX + hGap), area.MinY, area.MaxX, area.MaxY));
            }
        }

        /// <summary>
        /// Puts a block of <paramref name="blockWidth"/> × <paramref name="blockHeight"/> in a corner of
        /// <paramref name="area"/>, then keeps the larger of the two rectangles beside it for the other views:
        /// the full-width band above/below the block, or the full-height band left/right of it. (The packers
        /// fill rectangles only, so the L-shaped rest of the area is cut to one rectangle.)
        /// </summary>
        /// <returns>The block's rectangle and the rectangle left for the other views.</returns>
        public static (Box Block, Box Remaining) ReserveCorner(
            Box area, double blockWidth, double blockHeight, GroupPlacementRule corner, double hGap, double vGap)
        {
            if (!corner.IsCorner())
                throw new ArgumentOutOfRangeException(nameof(corner), "Not a corner rule.");

            double w = Math.Min(Math.Max(0, blockWidth), area.Width);
            double h = Math.Min(Math.Max(0, blockHeight), area.Height);
            bool top = corner == GroupPlacementRule.TopLeft || corner == GroupPlacementRule.TopRight;
            bool right = corner == GroupPlacementRule.TopRight || corner == GroupPlacementRule.BottomRight;

            double left = right ? area.MaxX - w : area.MinX;
            double bottom = top ? area.MaxY - h : area.MinY;
            var block = new Box(left, bottom, left + w, bottom + h);

            // Band above/below the block, full width.
            var band = top
                ? new Box(area.MinX, area.MinY, area.MaxX, Math.Max(area.MinY, block.MinY - vGap))
                : new Box(area.MinX, Math.Min(area.MaxY, block.MaxY + vGap), area.MaxX, area.MaxY);

            // Column beside the block, full height.
            var column = right
                ? new Box(area.MinX, area.MinY, Math.Max(area.MinX, block.MinX - hGap), area.MaxY)
                : new Box(Math.Min(area.MaxX, block.MaxX + hGap), area.MinY, area.MaxX, area.MaxY);

            return (block, column.Area > band.Area ? column : band);
        }

        /// <summary>
        /// Moves <paramref name="item"/> in <paramref name="list"/> so it sits where <paramref name="target"/>
        /// is now (before it when moving up, after it when moving down), as a drag-and-drop does. Returns false
        /// and changes nothing when either is missing or they are the same item.
        /// </summary>
        public static bool MoveTo<T>(IList<T> list, T item, T target)
        {
            if (list == null || item == null || target == null || Equals(item, target))
                return false;
            int from = list.IndexOf(item);
            int to = list.IndexOf(target);
            if (from < 0 || to < 0)
                return false;
            list.RemoveAt(from);
            list.Insert(to, item);
            return true;
        }

        /// <summary>
        /// Reading order of boxes from their centres: top row first (rows are centres within
        /// <paramref name="rowTolerance"/> of the row's first centre), left to right inside a row.
        /// </summary>
        /// <returns>Indices into <paramref name="centres"/> in reading order.</returns>
        public static List<int> ReadingOrder(IReadOnlyList<(double X, double Y)> centres, double rowTolerance)
        {
            var byY = Enumerable.Range(0, centres.Count).OrderByDescending(i => centres[i].Y).ToList();
            var result = new List<int>(centres.Count);
            int start = 0;
            while (start < byY.Count)
            {
                double rowY = centres[byY[start]].Y;
                int end = start;
                while (end < byY.Count && Math.Abs(centres[byY[end]].Y - rowY) <= rowTolerance)
                    end++;
                result.AddRange(byY.GetRange(start, end - start).OrderBy(i => centres[i].X));
                start = end;
            }
            return result;
        }

        /// <summary>
        /// Orders <paramref name="names"/> by <paramref name="savedOrder"/>: names found there come first, in
        /// that order; the rest follow in their current order. Used when a preset is applied.
        /// </summary>
        /// <returns>Indices into <paramref name="names"/> in the new order.</returns>
        public static List<int> ApplySavedOrder(IReadOnlyList<string> names, IReadOnlyList<string> savedOrder)
        {
            var rank = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < savedOrder.Count; i++)
                if (!rank.ContainsKey(savedOrder[i]))
                    rank[savedOrder[i]] = i;

            return Enumerable.Range(0, names.Count)
                .OrderBy(i => rank.TryGetValue(names[i], out int r) ? 0 : 1)
                .ThenBy(i => rank.TryGetValue(names[i], out int r) ? r : 0)
                .ThenBy(i => i)
                .ToList();
        }
    }
}
