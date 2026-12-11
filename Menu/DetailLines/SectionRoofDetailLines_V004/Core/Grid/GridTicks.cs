using System.Collections.Generic;
using System.Linq;

namespace Revit26_Plugin_Revised.SectionRoofDetailLines.V004.Core.Grid
{
    /// <summary>What a bulk tick does to the rows the grid is showing.</summary>
    public enum TickAction
    {
        /// <summary>Tick every row that can be drawn in.</summary>
        Tick,

        /// <summary>Untick every row.</summary>
        Untick,

        /// <summary>Tick what is unticked and untick what is ticked.</summary>
        Invert
    }

    /// <summary>
    /// The tick rules of the sections grid, kept away from the view model so they run and unit-test
    /// without WPF or Revit.
    /// <para>
    /// Every rule here works on the rows the grid is currently <em>showing</em>: a row hidden by a
    /// filter, or left out by the placed-sections switch, keeps its tick and is still drawn. That is
    /// V001's behaviour and it is kept on purpose, so narrowing the list never silently drops a
    /// section from the run.
    /// </para>
    /// </summary>
    public static class GridTicks
    {
        /// <summary>
        /// What the header check box should show for <paramref name="visible"/>: true when every row
        /// that can be drawn in is ticked, false when none is, null when it is a mix — the third
        /// state of a tri-state box.
        /// </summary>
        public static bool? HeaderState(IEnumerable<SectionRow> visible, ISet<long> ticked)
        {
            if (visible == null || ticked == null) return false;

            var drawable = visible.Where(r => r != null && r.CanDraw).ToList();
            if (drawable.Count == 0) return false;

            int on = drawable.Count(r => ticked.Contains(r.ViewKey));
            if (on == 0) return false;
            return on == drawable.Count ? true : null;
        }

        /// <summary>
        /// The ticks after <paramref name="action"/> is applied to <paramref name="visible"/>:
        /// <paramref name="ticked"/> with the visible rows changed and every hidden row left alone.
        /// A row that cannot be drawn in is never ticked, whatever the action.
        /// </summary>
        public static HashSet<long> Apply(
            IEnumerable<SectionRow> visible, ISet<long> ticked, TickAction action)
        {
            var next = ticked == null ? new HashSet<long>() : new HashSet<long>(ticked);
            if (visible == null) return next;

            foreach (SectionRow row in visible)
            {
                if (row == null) continue;

                if (!row.CanDraw)
                {
                    next.Remove(row.ViewKey);
                    continue;
                }

                switch (action)
                {
                    case TickAction.Tick:
                        next.Add(row.ViewKey);
                        break;
                    case TickAction.Untick:
                        next.Remove(row.ViewKey);
                        break;
                    case TickAction.Invert:
                        if (!next.Remove(row.ViewKey)) next.Add(row.ViewKey);
                        break;
                }
            }

            return next;
        }

        /// <summary>
        /// The ticks a freshly listed grid opens with: every row that can be drawn in, in the order
        /// <paramref name="visible"/> gives them, up to <paramref name="cap"/>. This is V001's
        /// opening behaviour — the cap is advisory, so a user can tick past it afterwards.
        /// </summary>
        public static HashSet<long> Initial(IEnumerable<SectionRow> visible, int cap)
        {
            var next = new HashSet<long>();
            if (visible == null || cap <= 0) return next;

            foreach (SectionRow row in visible)
            {
                if (row == null || !row.CanDraw) continue;
                if (next.Count >= cap) break;
                next.Add(row.ViewKey);
            }

            return next;
        }
    }
}
