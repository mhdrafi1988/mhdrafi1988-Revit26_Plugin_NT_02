using System.Collections.Generic;

namespace Revit26_Plugin_Revised.SheetAutoRearrange.V032.Core.Models
{
    /// <summary>
    /// V031 NEW. How the order of views inside a group is used when packing.
    /// </summary>
    public enum ViewOrderMode
    {
        /// <summary>
        /// The fill strategy packs by size, as before. Your order only decides between views of the
        /// same size (the packers sort with a stable sort, so equal views keep the order they are given in).
        /// </summary>
        BestFit,

        /// <summary>Views are placed exactly in your order: left to right, wrapping to the next row.</summary>
        KeepMyOrder,

        /// <summary>Sections are sorted by their detail (bubble) number; other views keep the master order.</summary>
        BubbleNumber,

        /// <summary>Views are sorted by their position on the parent view: left to right, top to bottom.</summary>
        ReadingOrder
    }

    /// <summary>
    /// V031 NEW. Where a view-type group goes on the sheet. Only used when "Group by view type" is on.
    /// NewRow is the default and is the V030 behaviour (each group starts below the one before it).
    /// </summary>
    public enum GroupPlacementRule
    {
        /// <summary>Starts below everything placed so far (V030 behaviour).</summary>
        NewRow,

        /// <summary>
        /// Carries on beside the group before it when there is room: in Keep-my-order mode it continues the
        /// same row flow; in Best-fit mode it fills the space to the right of the group before it, and starts a
        /// new row when it does not fit there.
        /// </summary>
        Continue,

        /// <summary>A full-height column down the left edge of the usable area.</summary>
        LeftStrip,

        /// <summary>A full-height column down the right edge of the usable area.</summary>
        RightStrip,

        /// <summary>Pinned to the top-left corner.</summary>
        TopLeft,

        /// <summary>Pinned to the top-right corner.</summary>
        TopRight,

        /// <summary>Pinned to the bottom-left corner.</summary>
        BottomLeft,

        /// <summary>Pinned to the bottom-right corner.</summary>
        BottomRight
    }

    /// <summary>V031 NEW. Helpers for <see cref="GroupPlacementRule"/>.</summary>
    public static class GroupPlacementRuleExtensions
    {
        /// <summary>True for the two full-height strip rules.</summary>
        public static bool IsStrip(this GroupPlacementRule rule) =>
            rule == GroupPlacementRule.LeftStrip || rule == GroupPlacementRule.RightStrip;

        /// <summary>True for the four corner-pin rules.</summary>
        public static bool IsCorner(this GroupPlacementRule rule) =>
            rule == GroupPlacementRule.TopLeft || rule == GroupPlacementRule.TopRight ||
            rule == GroupPlacementRule.BottomLeft || rule == GroupPlacementRule.BottomRight;

        /// <summary>True for strip and corner rules: the group gets its own reserved area.</summary>
        public static bool IsReserved(this GroupPlacementRule rule) => rule.IsStrip() || rule.IsCorner();
    }

    /// <summary>V031 NEW. A saved rule for one view type (settings file entry).</summary>
    public class GroupRuleEntry
    {
        /// <summary>View type name (Revit <c>ViewType</c> enum name, e.g. "Legend").</summary>
        public string ViewType { get; set; } = string.Empty;

        /// <summary>Placement rule for that view type.</summary>
        public GroupPlacementRule Rule { get; set; } = GroupPlacementRule.NewRow;
    }

    /// <summary>
    /// V031 NEW. A named, saved order: whether views are grouped, how the view order is used, the group order
    /// and rules, and the view order (by view name, applied wherever names match on the current sheet).
    /// </summary>
    public class OrderPreset
    {
        /// <summary>Name shown in the preset list.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>"Group by view type" switch.</summary>
        public bool GroupByViewType { get; set; }

        /// <summary>How the view order is used.</summary>
        public ViewOrderMode ViewOrderMode { get; set; } = ViewOrderMode.BestFit;

        /// <summary>Groups in placement order, each with its rule. View types are stored by enum name.</summary>
        public List<GroupRuleEntry> Groups { get; set; } = new();

        /// <summary>View names in placement order. Views not listed keep their place after the listed ones.</summary>
        public List<string> ViewOrder { get; set; } = new();
    }
}
